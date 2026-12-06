using System.Security.Cryptography;
using System.Text;

namespace Server.Accounts;

internal static class GameTicketKeys
{
    private static readonly byte[] MasterKey =
        RandomNumberGenerator.GetBytes(32);

    public static byte[] Derive(Guid ticketId)
    {
        if (ticketId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid game ticket ID.",
                nameof(ticketId));
        }

        byte[] data = Encoding.UTF8.GetBytes(
            $"game-01/ticket/v4/{ticketId:D}");

        return HMACSHA256.HashData(
            MasterKey,
            data);
    }
}
