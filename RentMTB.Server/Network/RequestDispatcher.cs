using RentMTB.Shared;
using RentMTB.Server.DAL;

namespace RentMTB.Server.Network;

public sealed class RequestDispatcher(DbHelper db)
{
    public async Task<Response> DispatchAsync(
        Request req,
        Session session,
        CancellationToken ct)
    {
        switch (req.Action)
        {
            case "PING":
                return PacketHelper.Reply(
                    req,
                    true,
                    "PONG",
                    new
                    {
                        serverTime = DateTimeOffset.UtcNow
                    }
                );

            case "DB_TEST":
                return PacketHelper.Reply(
                    req,
                    true,
                    "Database OK",
                    new
                    {
                        categoryCount = await db.TestAsync(ct)
                    }
                );

            default:
                return PacketHelper.Reply(
                    req,
                    false,
                    "ACTION_NOT_IMPLEMENTED"
                );
        }
    }
}