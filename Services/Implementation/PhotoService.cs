using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Ecommerce.Configuration;
using Ecommerce.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace Ecommerce.Services.Implementation;

public class PhotoService : IPhotoService
{
    private readonly Cloudinary _cloudinary;

    public PhotoService(IOptions<CloudinarySettings> config)
    {
        var acc = new Account(
            config.Value.CloudName,
            config.Value.ApiKey,
            config.Value.ApiSecret
        );
        _cloudinary = new Cloudinary(acc);
    }

    public async Task<UploadResult> AddPhotoAsync(IFormFile file, string folderName)
    {
        var uploadResult = new ImageUploadResult();
        if (file.Length > 0)
        {
            using var stream = file.OpenReadStream();
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = folderName,
                Transformation = new Transformation().Width(1000).Height(1000).Crop("limit")
            };
            uploadResult = await _cloudinary.UploadAsync(uploadParams);
        }
        return uploadResult;
    }

    public async Task<DeletionResult> DeletePhotoAsync(string publicId)
    {
        var deleteParams = new DeletionParams(publicId);
        var deletionResult = await _cloudinary.DestroyAsync(deleteParams);
        return deletionResult;
    }
}

