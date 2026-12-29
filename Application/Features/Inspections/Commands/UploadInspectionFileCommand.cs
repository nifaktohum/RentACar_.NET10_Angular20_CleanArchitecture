using Application.Services;
using MediatR;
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
  public async Task<Result<string>> Handle(UploadInspectionFileCommand _req, CancellationToken _token)
  {
    try
    {
      var uploadDto = new FileInspecUploadDto(
          FileStream: _req.FileStream,
          FileName: _req.FileName,
          ContentType: _req.ContentType,
          Length: _req.Length,
          DocumentNumber: _req.DocumentNumber,
          VehicleInfo: _req.VehicleInfo,
          IsPickup: _req.IsPickup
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