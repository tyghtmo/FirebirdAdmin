namespace FirebirdAdmin.Services.Security
{
    public interface ICredentialManager
    {
        string Encrypt(string plainText);
        string Decrypt(string cipherText);
    }
}
