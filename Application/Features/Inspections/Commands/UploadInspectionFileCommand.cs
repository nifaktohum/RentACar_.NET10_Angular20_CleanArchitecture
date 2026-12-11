using Application.Features.VehicleImages.Dto;
using Application.Services;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using TS.Result;

namespace Application.Features.Inspections.Commands;

public sealed record UploadInspectionFileCommand(
                          Stream FileStream,
                          string FileName,
                          string ContentType,
                          long Length,
                          string DocumentNumber, 
                          string VehicleInfo,
                          bool IsPickup
                      ) : IRequest<Result<string>>;

public sealed class UploadInspectionFileCommandHandler(
                        IInspectionFileService _fileService
                    ) : IRequestHandler<UploadInspectionFileCommand, Result<string>>
{

  private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp", ".mp4", ".mov"];
  private const long MaxFileSize = 50 * 1024 * 1024; // 50 MB
  public async Task<Result<string>> Handle(UploadInspectionFileCommand _req, CancellationToken _token)
  {
    try
    {
      var uploadDto = new FileInspecUploadDto(
                              _req.FileStream,
                              _req.FileName,
                              _req.ContentType,
                              _req.Length,
                              _req.DocumentNumber,
                              _req.VehicleInfo,
                              _req.IsPickup
                          );

      var url = await _fileService.SaveInspectionFileAsync(uploadDto, _token);

      return Result<string>.Succeed(url);
    }
    catch (ArgumentException ex)
    {
      return Result<string>.Failure(400, ex.Message);
    }
    catch (Exception ex)
    {
      return Result<string>.Failure(500, $"Dosya yüklenirken hata: {ex.Message}");
    }
  }
}