namespace Gorinich.Services.FileStorage
{
    public class LocalFileStorage : IFileStorage
    {
        private readonly string _root;

        public LocalFileStorage(IWebHostEnvironment env)
        {
            _root = Path.Combine(env.ContentRootPath, "uploads");
            Directory.CreateDirectory(_root);
        }

        public async Task<string> SaveAsync(IFormFile file, CancellationToken ct)
        {
            var key = Guid.NewGuid().ToString("N");
            await using var fs = File.Create(Path.Combine(_root, key));
            await file.CopyToAsync(fs, ct);
            return key;
        }

        public Stream OpenRead(string key) => File.OpenRead(Path.Combine(_root, key));

        public void Delete(string key)
        {
            var path = Path.Combine(_root, key);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
