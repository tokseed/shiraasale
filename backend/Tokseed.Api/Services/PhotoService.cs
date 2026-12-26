using Microsoft.EntityFrameworkCore;
using Tokseed.Api.Data;
using Tokseed.Api.Exceptions;
using Tokseed.Api.Models;
#if !OFFLINE_SDK
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;
#endif

namespace Tokseed.Api.Services;

public sealed class PhotoService(CatalogDb db)
{
    public const int Limit = 5 * 1024 * 1024;

    public async Task<byte[]> Get(int id, CancellationToken token) =>
        await db.Photos.AsNoTracking().Where(photo => photo.ProductId == id)
            .Select(photo => photo.Bytes).SingleOrDefaultAsync(token)
        ?? throw new ApiException(404, "Photo not found.");

    public Task Upload(int id, string seller, IFormFile file, CancellationToken token)
    {
#if OFFLINE_SDK
        throw new ApiException(503, "Image processing is unavailable in the offline verification build.");
#else
        return Store(id, seller, file, token);
#endif
    }

#if !OFFLINE_SDK
    private async Task Store(int id, string seller, IFormFile file, CancellationToken token)
    {
        var product = await db.Products.FindAsync([id], token) ?? throw new ApiException(404, "Product not found.");
        if (product.SellerId != seller) throw new ApiException(403, "This listing belongs to another seller.");
        if (file.Length is <= 0 or > Limit) throw new ApiException(400, "The image must be at most 5 MiB.");

        await using var stream = file.OpenReadStream();
        using var output = new MemoryStream();
        try
        {
            var format = await Image.DetectFormatAsync(stream, token);
            if (format.Name is not ("JPEG" or "PNG" or "Webp" or "WEBP"))
                throw new ApiException(400, "Upload a JPEG, PNG or WebP photo.");

            stream.Position = 0;
            var size = await Image.IdentifyAsync(stream, token);
            if ((long)size.Width * size.Height > 16_000_000)
                throw new ApiException(400, "The image must be at most 16 megapixels.");

            stream.Position = 0;
            using var image = await Image.LoadAsync(new DecoderOptions { MaxFrames = 1 }, stream, token);
            image.Mutate(operation => operation.AutoOrient().Resize(new ResizeOptions
            {
                Mode = ResizeMode.Max, Size = new Size(1600, 1600)
            }));
            await image.SaveAsJpegAsync(output, new JpegEncoder { Quality = 88, SkipMetadata = true }, token);
        }
        catch (Exception error) when (error is InvalidImageContentException or UnknownImageFormatException or NotSupportedException)
        {
            throw new ApiException(400, "The file could not be decoded as a supported photo.");
        }

        var photo = await db.Photos.FindAsync([id], token);
        if (photo == null)
        {
            photo = new ProductPhoto { ProductId = id };
            db.Photos.Add(photo);
        }
        photo.Bytes = output.ToArray();
        product.ImageUrl = $"/api/products/{id}/photo";
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException)
        {
            throw new ApiException(409, "The listing changed during the upload. Refresh and retry.");
        }
    }
#endif
}
