namespace HotelCRM.GUI.Ui;

/// <summary>
/// Saves pictures uploaded on frm202 (room types) and frm204 (gifts) into the uploads folder, served under
/// "/uploads/{folder}". Accepts only JPEG, PNG and WebP up to 1 MB, checked by extension and by the first bytes
/// of the file, so a renamed script is refused. Files get a new random name: the user's file name never reaches
/// the disk. SVG is not accepted because it can carry script.
/// </summary>
public sealed class UploadedImageStore
{
    /// <summary>Folder of gift pictures.</summary>
    public const string Rewards = "rewards";

    /// <summary>Folder of room type pictures.</summary>
    public const string RoomTypes = "room-types";

    /// <summary>Largest accepted file.</summary>
    public const long MaxBytes = 1024 * 1024;

    /// <summary>File extensions offered by the file picker.</summary>
    public const string Accept = ".jpg,.jpeg,.png,.webp";

    private static readonly string[] Folders = [Rewards, RoomTypes];

    private readonly string _root;

    /// <summary>Creates the store over <paramref name="uploadsRoot"/> and its picture folders (created when missing).</summary>
    public UploadedImageStore(string uploadsRoot)
    {
        _root = uploadsRoot;
        foreach (string folder in Folders)
        {
            Directory.CreateDirectory(Path.Combine(_root, folder));
        }
    }

    /// <summary>Checks and saves the file; on success gives its site path, else a Vietnamese message for the form.</summary>
    /// <param name="file">Uploaded file.</param>
    /// <param name="folder"><see cref="Rewards"/> or <see cref="RoomTypes"/>.</param>
    /// <param name="path">Site path of the saved picture.</param>
    /// <param name="error">Why the file was refused.</param>
    public bool TrySave(IFormFile file, string folder, out string? path, out string error)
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
        using (FileStream target = File.Create(Path.Combine(_root, folder, name)))
        {
            file.CopyTo(target);
        }

        path = $"/uploads/{folder}/{name}";
        return true;
    }

    /// <summary>Deletes a picture this store saved earlier; built-in pictures (under /img) are left alone.</summary>
    public void DeleteIfUploaded(string? path)
    {
        string? folder = Folders.FirstOrDefault(f => path?.StartsWith($"/uploads/{f}/", StringComparison.Ordinal) == true);
        if (folder is null)
        {
            return;
        }

        string file = Path.Combine(_root, folder, Path.GetFileName(path!));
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
