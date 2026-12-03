using AutoMapper;
using Workora.Application.Features.Documents.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Documents.Mappings;

/// <summary>
/// AutoMapper profile for Document entities.
/// </summary>
public class DocumentMappingProfile : Profile
{
    /// <summary>
    /// Initializes mapping rules for Document.
    /// </summary>
    public DocumentMappingProfile()
    {
        CreateMap<Document, DocumentDto>()
            // DocumentDto is a positional record: AutoMapper fills it through the constructor, so the computed
            // name must be a constructor-parameter mapping (ForMember is ignored for constructor parameters).
            .ForCtorParam(nameof(DocumentDto.EmployeeName), opt => opt.MapFrom(s => s.Employee != null ? $"{s.Employee.FirstName} {s.Employee.LastName}".Trim() : null));
    }
}
