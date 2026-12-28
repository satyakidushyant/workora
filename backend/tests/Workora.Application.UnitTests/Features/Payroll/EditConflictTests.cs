using Microsoft.Extensions.Logging.Abstractions;
using AutoMapper;
using FluentAssertions;
using Moq;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Handlers;
using Workora.Application.Features.Payroll.Mappings;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.UnitTests.Features.Payroll;

/// <summary>A save carries the version the editor loaded, so a save over someone else's change is refused (NFR-CONC.1).</summary>
public class EditConflictTests
{
    private readonly Mock<ISalaryStructureRepository> _structures = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<PayrollMappingProfile>(), NullLoggerFactory.Instance).CreateMapper();
    private readonly SalaryStructure _structure = SalaryStructure.Create(3, "Staff");

    public EditConflictTests()
    {
        _structures.Setup(r => r.GetWithComponentsAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(_structure);
    }

    private Task Save(uint? version) => new UpdateSalaryStructureCommandHandler(_structures.Object, _unitOfWork.Object, _mapper, new FakeEntityIdResolver())
        .Handle(new UpdateSalaryStructureCommand(FakeEntityIdResolver.Uuid(5), "Staff 2026", null, Array.Empty<CreateSalaryComponentDto>(), version), CancellationToken.None);

    [Fact]
    public async Task The_loaded_version_is_checked_before_saving()
    {
        var order = new List<string>();
        _unitOfWork.Setup(u => u.ExpectVersion(_structure, 41u)).Callback(() => order.Add("expect"));
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).Callback(() => order.Add("save")).ReturnsAsync(1);

        await Save(41);

        order.Should().Equal("expect", "save");
    }

    [Fact]
    public async Task Callers_that_send_no_version_still_save()
    {
        await Save(null);

        _unitOfWork.Verify(u => u.ExpectVersion(_structure, null), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void The_version_is_returned_with_the_record()
    {
        typeof(SalaryStructureDto).GetProperty("Version")!.PropertyType.Should().Be(typeof(uint));
        _mapper.Map<SalaryStructureDto>(_structure).Version.Should().Be(_structure.Version);
    }
}
