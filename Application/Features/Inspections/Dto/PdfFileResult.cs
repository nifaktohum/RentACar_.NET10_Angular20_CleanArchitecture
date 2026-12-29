namespace Application.Features.Inspections.Dto;

public sealed record PdfFileResult(byte[] PdfBytes, string FileName);