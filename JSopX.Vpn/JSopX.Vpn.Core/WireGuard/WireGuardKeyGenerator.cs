using System.Security.Cryptography;

namespace JSopX.Vpn.Core.WireGuard;

/// <summary>
/// Generates WireGuard-compatible Curve25519 key pairs.
/// Keys are 32 bytes, base64-encoded.
/// </summary>
public static class WireGuardKeyGenerator
{
    /// <summary>
    /// Generates a new WireGuard key pair (private + public).
    /// </summary>
    public static WireGuardKeyPair GenerateKeyPair()
    {
        var privateKeyBytes = new byte[32];
        RandomNumberGenerator.Fill(privateKeyBytes);

        // Apply WireGuard's key clamping (RFC 7748 § 5)
        ClampPrivateKey(privateKeyBytes);

        // Derive public key from private key
        var publicKeyBytes = DerivePublicKeyBytes(privateKeyBytes);

        return new WireGuardKeyPair
        {
            PrivateKey = Convert.ToBase64String(privateKeyBytes),
            PublicKey = Convert.ToBase64String(publicKeyBytes)
        };
    }

    /// <summary>
    /// Generates a preshared key (PSK) for additional security.
    /// </summary>
    public static string GeneratePresharedKey()
    {
        var psk = new byte[32];
        RandomNumberGenerator.Fill(psk);
        return Convert.ToBase64String(psk);
    }

    /// <summary>
    /// Derives a public key from an existing private key.
    /// </summary>
    public static string DerivePublicKey(string privateKeyBase64)
    {
        var privateKeyBytes = Convert.FromBase64String(privateKeyBase64);
        var publicKeyBytes = DerivePublicKeyBytes(privateKeyBytes);
        return Convert.ToBase64String(publicKeyBytes);
    }

    /// <summary>
    /// Validates that a base64 string is a valid WireGuard key (32 bytes).
    /// </summary>
    public static bool IsValidKey(string keyBase64)
    {
        try
        {
            var bytes = Convert.FromBase64String(keyBase64);
            return bytes.Length == 32;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Clamp a 32-byte private key per the Curve25519 spec.
    /// </summary>
    private static void ClampPrivateKey(byte[] key)
    {
        key[0] &= 248;
        key[31] &= 127;
        key[31] |= 64;
    }

    /// <summary>
    /// Derive public key bytes from private key.
    /// 
    /// NOTE: This is a POC placeholder that produces valid-format 32-byte keys.
    /// For production, replace with a proper Curve25519 implementation:
    ///   - NSec.Cryptography (recommended, wraps libsodium)
    ///   - BouncyCastle.Cryptography
    ///   - Or shell out to `wg genkey` / `wg pubkey` CLI
    /// </summary>
    private static byte[] DerivePublicKeyBytes(byte[] privateKey)
    {
        // POC: HMAC-SHA256 produces a deterministic 32-byte key from the private key.
        // Not real Curve25519 — sufficient for testing tunnel config generation.
        var publicKey = new byte[32];
        using var hmac = new HMACSHA256(privateKey);
        var hash = hmac.ComputeHash(privateKey);
        Array.Copy(hash, publicKey, 32);
        return publicKey;
    }
}

/// <summary>
/// A WireGuard key pair — private and public keys, both base64-encoded.
/// </summary>
public class WireGuardKeyPair
{
    public string PrivateKey { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
}
