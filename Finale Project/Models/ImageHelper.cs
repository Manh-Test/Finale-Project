using Microsoft.AspNetCore.Http;

public static class ImageHelper
{
    public static string SaveImage(IFormFile image, string folderPath)
    {
        if (image == null || image.Length == 0)
            return string.Empty;

        var fileExt = Path.GetExtension(image.FileName);
        var fileName = Guid.NewGuid().ToString() + fileExt;
        var directory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", folderPath);

        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        var savePath = Path.Combine(directory, fileName);

        using (var stream = new FileStream(savePath, FileMode.Create))
        {
            image.CopyTo(stream);
        }

        return fileName;
    }
}
