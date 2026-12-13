using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace ExamSchedulingSystem.Networking
{
    // Only timetable fields are shared, not student records or credentials.
    internal sealed record RemoteExam(string Course, string Date, string Start, string End, string Room, int Students);
    internal sealed record ScheduleResponse(int? ScheduleId, RemoteExam[] Rows, string? Error = null);

    // TCP is a byte stream, so the response starts with a four-byte length.
    internal static class ScheduleProtocol
    {
        internal static readonly byte[] Request = Encoding.ASCII.GetBytes("GET_SCHEDULE");
        internal const int MaxResponseBytes = 8 * 1024 * 1024;

        internal static async Task SendAsync(NetworkStream stream, ScheduleResponse response, CancellationToken token)
        {
            byte[] body = JsonSerializer.SerializeToUtf8Bytes(response);
            if (body.Length > MaxResponseBytes)
                body = JsonSerializer.SerializeToUtf8Bytes(new ScheduleResponse(null, [], "Timetable is too large to transfer."));

            byte[] header = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(header, body.Length);
            await stream.WriteAsync(header, token);
            await stream.WriteAsync(body, token);
        }

        internal static async Task<ScheduleResponse> ReceiveAsync(NetworkStream stream, CancellationToken token)
        {
            byte[] header = new byte[4];
            await stream.ReadExactlyAsync(header, token);
            int length = BinaryPrimitives.ReadInt32BigEndian(header);
            if (length <= 0 || length > MaxResponseBytes)
                throw new InvalidDataException("Invalid response length.");

            byte[] body = new byte[length];
            await stream.ReadExactlyAsync(body, token);
            var result = JsonSerializer.Deserialize<ScheduleResponse>(body);
            if (result == null || result.Rows == null)
                throw new InvalidDataException("Invalid timetable response.");
            return result;
        }
    }

    internal static class ScheduleClient
    {
        internal static async Task<ScheduleResponse> FetchAsync(string host, int port, CancellationToken cancellationToken)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            var token = timeout.Token;
            using var client = new TcpClient();
            await client.ConnectAsync(host, port, token);
            using var stream = client.GetStream();
            await stream.WriteAsync(ScheduleProtocol.Request, token);
            return await ScheduleProtocol.ReceiveAsync(stream, token);
        }
    }
}
