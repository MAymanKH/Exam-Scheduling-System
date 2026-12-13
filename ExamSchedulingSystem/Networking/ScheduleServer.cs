using System.Data;
using System.Net;
using System.Net.Sockets;
using ExamSchedulingSystem.Scheduling.Data;
using ExamSchedulingSystem.Scheduling.Services;

namespace ExamSchedulingSystem.Networking
{
    internal static class ScheduleServer
    {
        // Run this task without blocking the UI. Stop accepting when cancelled.
        internal static async Task RunAsync(IPAddress address, int port, CancellationToken token)
        {
            var listener = new TcpListener(address, port);
            var clients = new List<Task>();
            listener.Start();
            try
            {
                while (!token.IsCancellationRequested)
                {
                    clients.RemoveAll(task => task.IsCompletedSuccessfully);
                    // Bound the number of simultaneous database/network requests.
                    if (clients.Count >= 8)
                    {
                        await Task.WhenAny(clients).WaitAsync(token).ConfigureAwait(false);
                        clients.RemoveAll(task => task.IsCompletedSuccessfully);
                    }

                    TcpClient client = await listener.AcceptTcpClientAsync(token).ConfigureAwait(false);
                    clients.Add(HandleClientAsync(client, token));
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // Normal server shutdown.
            }
            finally
            {
                listener.Stop();
                await Task.WhenAll(clients).ConfigureAwait(false);
            }
        }

        private static async Task HandleClientAsync(TcpClient client, CancellationToken serverToken)
        {
            using (client)
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(serverToken))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                var token = timeout.Token;
                try
                {
                    using var stream = client.GetStream();
                    byte[] request = new byte[ScheduleProtocol.Request.Length];
                    await stream.ReadExactlyAsync(request, token).ConfigureAwait(false);

                    ScheduleResponse response;
                    if (!request.SequenceEqual(ScheduleProtocol.Request))
                    {
                        response = new ScheduleResponse(null, [], "Unknown request.");
                    }
                    else
                    {
                        try
                        {
                            // Existing scheduling reads are synchronous; move them off the UI thread.
                            response = await Task.Run(ReadLatestSchedule, token).ConfigureAwait(false);
                        }
                        catch (Exception) when (!token.IsCancellationRequested)
                        {
                            response = new ScheduleResponse(null, [], "Could not read the timetable from the database.");
                        }
                    }

                    await ScheduleProtocol.SendAsync(stream, response, token).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    // A disconnected, timed-out or malformed client must not stop the server.
                }
            }
        }

        private static ScheduleResponse ReadLatestSchedule()
        {
            var service = new SchedulingService(new SchedulingRepository(Database.CreateConnection));
            int? scheduleId = service.GetLatestScheduleId();
            if (scheduleId == null)
                return new ScheduleResponse(null, []);

            using DataTable details = service.GetScheduleDetails(scheduleId.Value);
            // Match the Timetable form: one row per exam/room, combining consecutive slots.
            var rows = details.Rows.Cast<DataRow>()
                .GroupBy(row => (ExamId: (int)row["ExamID"], Room: (string)row["RoomName"]))
                .Select(exam =>
                {
                    var first = exam.First();
                    return new RemoteExam(
                        (string)first["CourseName"],
                        ((DateTime)first["ExamDate"]).ToString("dd MMM yyyy"),
                        exam.Min(row => (TimeSpan)row["StartTime"]).ToString(@"hh\:mm"),
                        exam.Max(row => (TimeSpan)row["EndTime"]).ToString(@"hh\:mm"),
                        exam.Key.Room,
                        (int)first["Students"]);
                }).ToArray();
            return new ScheduleResponse(scheduleId, rows);
        }
    }
}
