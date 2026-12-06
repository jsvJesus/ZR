using System.Security.Cryptography;

namespace Network.Security;

public static class GameKeyExchange
{
    public static ECDiffieHellman Create()
    {
        return ECDiffieHellman.Create(
            ECCurve.NamedCurves.nistP256);
    }

    public static byte[] Derive(
        ECDiffieHellman localKey,
        byte[] remotePublicKey,
        byte[] ticketSecret,
        byte[] transcript)
    {
        if (remotePublicKey is null ||
            remotePublicKey.Length is < 1 or > 128 ||
            ticketSecret.Length != 32 ||
            transcript.Length != 32)
        {
            throw new CryptographicException(
                "Invalid game key exchange parameters.");
        }

        using ECDiffieHellman remoteKey = Create();

        remoteKey.ImportSubjectPublicKeyInfo(
            remotePublicKey,
            out int bytesRead);

        ECParameters parameters =
            remoteKey.ExportParameters(false);

        if (bytesRead != remotePublicKey.Length ||
            parameters.Curve.Oid.Value != "1.2.840.10045.3.1.7")
        {
            throw new CryptographicException(
                "Unsupported game key exchange.");
        }

        using ECDiffieHellmanPublicKey publicKey =
            remoteKey.PublicKey;

        byte[] sharedSecret =
            localKey.DeriveRawSecretAgreement(publicKey);

        try
        {
            return HKDF.DeriveKey(
                HashAlgorithmName.SHA256,
                sharedSecret,
                32,
                ticketSecret,
                transcript);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(
                sharedSecret);
        }
    }

    public static bool TryParseTicket(
        string? ticket,
        out string ticketId,
        out byte[] secret)
    {
        ticketId = string.Empty;
        secret = [];

        if (ticket is null || ticket.Length != 101)
        {
            return false;
        }

        if (ticket[36] != '.' ||
            !Guid.TryParseExact(
                ticket[..36],
                "D",
                out Guid id) ||
            id == Guid.Empty)
        {
            return false;
        }

        try
        {
            secret = Convert.FromHexString(
                ticket[37..]);
        }
        catch (FormatException)
        {
            return false;
        }

        ticketId = id.ToString("D");

        return true;
    }
}
