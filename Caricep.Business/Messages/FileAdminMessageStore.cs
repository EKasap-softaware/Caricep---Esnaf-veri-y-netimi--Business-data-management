using System.Text.Json;
using ksp1.Models;

namespace ksp1.Services
{
    public class FileAdminMessageStore : IAdminMessageStore
    {
        private readonly string _filePath;
        private readonly SemaphoreSlim _lock = new(1, 1);
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = null,
            WriteIndented = true
        };

        public FileAdminMessageStore(IWebHostEnvironment environment)
        {
            var folder = Path.Combine(environment.ContentRootPath, "App_Data", "AdminMessages");
            Directory.CreateDirectory(folder);
            _filePath = Path.Combine(folder, "messages.json");
        }

        public async Task<List<AdminMessage>> GetAllAsync()
        {
            await _lock.WaitAsync();
            try
            {
                return await ReadUnsafeAsync();
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task AddAsync(AdminMessage message)
        {
            await _lock.WaitAsync();
            try
            {
                var messages = await ReadUnsafeAsync();
                messages.Add(message);
                await WriteUnsafeAsync(messages);
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<bool> MarkReadAsync(string id)
        {
            await _lock.WaitAsync();
            try
            {
                var messages = await ReadUnsafeAsync();
                var message = messages.FirstOrDefault(x => x.Id == id);
                if (message == null)
                {
                    return false;
                }

                message.IsRead = true;
                message.ReadAt = DateTime.Now;
                await WriteUnsafeAsync(messages);
                return true;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<bool> DeleteAsync(string id)
        {
            await _lock.WaitAsync();
            try
            {
                var messages = await ReadUnsafeAsync();
                var removed = messages.RemoveAll(x => x.Id == id) > 0;
                if (removed)
                {
                    await WriteUnsafeAsync(messages);
                }

                return removed;
            }
            finally
            {
                _lock.Release();
            }
        }

        private async Task<List<AdminMessage>> ReadUnsafeAsync()
        {
            if (!File.Exists(_filePath))
            {
                return new List<AdminMessage>();
            }

            await using var stream = File.OpenRead(_filePath);
            return await JsonSerializer.DeserializeAsync<List<AdminMessage>>(stream, JsonOptions)
                ?? new List<AdminMessage>();
        }

        private async Task WriteUnsafeAsync(List<AdminMessage> messages)
        {
            var ordered = messages
                .OrderByDescending(x => x.CreatedAt)
                .ToList();
            await using var stream = File.Create(_filePath);
            await JsonSerializer.SerializeAsync(stream, ordered, JsonOptions);
        }
    }
}
