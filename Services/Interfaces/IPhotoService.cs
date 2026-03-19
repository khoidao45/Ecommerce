using CloudinaryDotNet.Actions;

namespace Ecommerce.Services.Interfaces;

public interface IPhotoService
{
    Task<UploadResult> AddPhotoAsync(IFormFile file, string folderName);
    Task<DeletionResult> DeletePhotoAsync(string publicId);
}

