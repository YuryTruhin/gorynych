namespace Gorinich.Services.FileStorage
{
    public interface IFileStorage
    {
        Task<string> SaveAsync(IFormFile file, CancellationToken ct);
        Stream OpenRead(string key);
        void Delete(string key);
    }
}
