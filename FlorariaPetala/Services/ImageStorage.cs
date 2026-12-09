namespace FlorariaPetala.Services;

// Salvează imaginile încărcate de admin în wwwroot/uploads.
public class ImageStorage(IWebHostEnvironment env)
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
    public const long MaxBytes = 5 * 1024 * 1024;

    public string? Validate(IFormFile? file)
    {
        if (file is null || file.Length == 0) return null;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return "Sunt acceptate doar imagini (jpg, png, webp, gif).";
        if (file.Length > MaxBytes) return "Imaginea poate avea maxim 5 MB.";
        return null;
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        var folder = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using var stream = File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(stream);
        return $"/uploads/{fileName}";
    }

    // Șterge doar imaginile încărcate (nu pe cele din datele demo).
    public void Delete(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/")) return;
        var path = Path.Combine(env.WebRootPath, "uploads", Path.GetFileName(url));
        if (File.Exists(path)) File.Delete(path);
    }
}
