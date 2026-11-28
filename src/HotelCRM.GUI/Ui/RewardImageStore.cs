namespace HotelCRM.GUI.Ui;

/// <summary>
/// Saves gift pictures uploaded on frm204 into the uploads folder (served at <see cref="RequestPath"/>).
/// Accepts only JPEG, PNG and WebP up to 1 MB, checked by extension and by the first bytes of the file, so a
/// renamed script is refused. Files get a new random name: the user's file name never reaches the disk.
/// SVG is not accepted because it can carry script.
/// </summary>
public sealed class RewardImageStore
{
    /// <summary>Largest accepted file.</summary>
    public const long MaxBytes = 1024 * 1024;

    /// <summary>Address under which the saved pictures are served.</summary>
    public const string RequestPath = "/uploads/rewards";

    /// <summary>File extensions offered by the file picker.</summary>
    public const string Accept = ".jpg,.jpeg,.png,.webp";

    private readonly string _folder;

    /// <summary>Creates the store over <paramref name="uploadsRoot"/>/rewards (created when missing).</summary>
    public RewardImageStore(string uploadsRoot)
    {
        _folder = Path.Combine(uploadsRoot, "rewards");
        Directory.CreateDirectory(_folder);
    }

    /// <summary>Checks and saves the file; on success gives its site path, else a Vietnamese message for the form.</summary>
    public bool TrySave(IFormFile file, out string? path, out string error)
    {
        path = null;
        error = string.Empty;
        string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (file.Length == 0 || file.Length > MaxBytes)
        {
            error = "Ảnh phải có dung lượng từ 1 byte đến 1 MB.";
            return false;
        }

        byte[] head = new byte[12];
        using (Stream stream = file.OpenReadStream())
        {
            stream.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
        }

        string? kind = Detect(head);
        bool extensionMatches = kind switch
        {
            ".jpg" => extension is ".jpg" or ".jpeg",
            ".png" => extension == ".png",
            ".webp" => extension == ".webp",
            _ => false,
        };
        if (kind is null || !extensionMatches)
        {
            error = "Chỉ nhận ảnh JPG, PNG hoặc WebP.";
            return false;
        }

        string name = $"{Guid.NewGuid():N}{kind}";
        using (FileStream target = File.Create(Path.Combine(_folder, name)))
        {
            file.CopyTo(target);
        }

        path = $"{RequestPath}/{name}";
        return true;
    }

    /// <summary>Deletes a picture this store saved earlier; built-in pictures (other folders) are left alone.</summary>
    public void DeleteIfUploaded(string? path)
    {
        if (path is null || !path.StartsWith(RequestPath + "/", StringComparison.Ordinal))
        {
            return;
        }

        string file = Path.Combine(_folder, Path.GetFileName(path));
        if (File.Exists(file))
        {
            File.Delete(file);
        }
    }

    /// <summary>Real type from the first bytes: JPEG FF D8 FF, PNG 89 50 4E 47, WebP "RIFF....WEBP".</summary>
    private static string? Detect(byte[] h)
    {
        if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF)
        {
            return ".jpg";
        }

        if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47)
        {
            return ".png";
        }

        bool riff = h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F';
        bool webp = h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P';
        return riff && webp ? ".webp" : null;
    }
}
