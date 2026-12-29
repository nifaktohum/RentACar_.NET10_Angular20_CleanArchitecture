using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Services;
using MediatR;
using TS.Result;

namespace Application.Features.Inspections.Commands;

public sealed record DeleteTempFileCommand(string RelativeUrl) : IRequest<Result<bool>>;

public sealed class DeleteTempFileCommandHandler(
                        IInspectionFileService _fileService
                    ) : IRequestHandler<DeleteTempFileCommand, Result<bool>>
{
  public Task<Result<bool>> Handle(DeleteTempFileCommand _req, CancellationToken _token)
  {
    _fileService.DeleteInspectionFile(_req.RelativeUrl);
    return Task.FromResult(Result<bool>.Succeed(true));
  }
}