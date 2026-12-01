namespace CBK.Web.Services;

public sealed class PurchaseOrderDocuments(IWebHostEnvironment environment, IConfiguration configuration,
    ILogger<PurchaseOrderDocuments> logger)
{
    public const long MaxBytes = 10 * 1024 * 1024;

    public static async Task<bool> IsPdfAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is < 5 or > MaxBytes ||
            !string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
            return false;

        using var input = file.OpenReadStream();
        var header = new byte[5];
        return await input.ReadAtLeastAsync(header, header.Length, false, cancellationToken) == header.Length &&
            header.AsSpan().SequenceEqual("%PDF-"u8);
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var key = Guid.NewGuid().ToString("N");
        var path = GetPath(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            await using (output)
            {
                await file.CopyToAsync(output, cancellationToken);
            }
            return key;
        }
        catch
        {
            Delete(key);
            throw;
        }
    }

    public Stream OpenRead(string key) => File.OpenRead(GetPath(key));

    public void Delete(string key)
    {
        try
        {
            File.Delete(GetPath(key));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Could not remove purchase order document {DocumentKey}.", key);
        }
    }

    private string GetPath(string key)
    {
        if (!Guid.TryParseExact(key, "N", out _))
            throw new IOException("Invalid purchase order document key.");

        var root = Path.GetFullPath(configuration["PurchaseOrderDocuments:Path"]
            ?? Path.Combine("Documents", "PurchaseOrders"), environment.ContentRootPath);
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var relative = Path.GetRelativePath(webRoot, root);
        if (!(Path.IsPathRooted(relative) || relative == ".." ||
            relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
            throw new IOException("Purchase order documents must be stored outside the web root.");

        return Path.Combine(root, key + ".pdf");
    }
}
