using Application.Services;
using Domain.Entities.Reservations.Form;
using Domain.Repositories;
using GenericRepository;
using MediatR;
using TS.Result;

namespace Application.Features.Inspections.Commands;

public sealed record DeleteInspectionPhotoCommand(Guid PhotoId) : IRequest<Result<bool>>;

public sealed class DeleteInspectionPhotoCommandHandler(
                        IGenericRepository<InspectionPhoto> _genericRepo,
                        IInspectionFileService _fileService,
                        IUnitOfWork _unit
                    ) : IRequestHandler<DeleteInspectionPhotoCommand, Result<bool>>
{
  public async Task<Result<bool>> Handle(DeleteInspectionPhotoCommand _req, CancellationToken _token)
  {
    try
    {
      var photo = await _genericRepo.GetByIdAsync(_req.PhotoId, _token);
      if (photo == null) return Result<bool>.Failure(404, "Fotoğraf bulunamadı!");

      // 1. Fiziksel dosyayı sil
      _fileService.DeleteInspectionFile(photo.PhotoUrl);

      // 2. Veritabanından sil
      _genericRepo.Delete(photo);
      await _unit.SaveChangesAsync(_token);

      return Result<bool>.Succeed(true);
    }
    catch (Exception ex)
    {
      return Result<bool>.Failure(500, $"Silme hatası: {ex.Message}");
    }
  }
}