using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Application.Features.TextMessages.Commands;
using Workora.Application.Features.TextMessages.Common;
using Workora.Application.Features.TextMessages.DTOs;
using Workora.Application.Features.TextMessages.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.TextMessages.Handlers;

/// <summary>The active company's text message status, test text and log (FR-37.2).</summary>
public class SmsHandlers :
    IRequestHandler<GetSmsStatusQuery, ApiResponse<SmsStatusDto>>,
    IRequestHandler<SendTestSmsCommand, ApiResponse<OutboundSmsDto>>,
    IRequestHandler<GetSmsLogQuery, ApiResponse<OutboundSmsPageDto>>,
    IRequestHandler<RetrySmsCommand, ApiResponse<OutboundSmsDto>>
{
    private readonly ISmsOutbox _texts;
    private readonly ISmsOutboxRepository _outbox;
    private readonly ISmsTransport _transport;
    private readonly ICompanySettings _settings;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    public SmsHandlers(ISmsOutbox texts, ISmsOutboxRepository outbox, ISmsTransport transport, ICompanySettings settings, ITenantContext tenant,
        IUnitOfWork unitOfWork, IDateTimeProvider clock)
    {
        _texts = texts;
        _outbox = outbox;
        _transport = transport;
        _settings = settings;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    public async Task<ApiResponse<SmsStatusDto>> Handle(GetSmsStatusQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<SmsStatusDto>.Fail(SmsMessages.NoCompany);
        var enabled = await _settings.GetAsync(companyId, CompanySettingCatalog.SmsNotifications, cancellationToken) == 1m;
        var (employees, withNumber) = await _outbox.CountNumbersAsync(companyId, cancellationToken);
        return ApiResponse<SmsStatusDto>.Success(new SmsStatusDto(enabled, _transport.Mode, employees, withNumber));
    }

    public async Task<ApiResponse<OutboundSmsDto>> Handle(SendTestSmsCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<OutboundSmsDto>.Fail(SmsMessages.NoCompany);
        if (SmsText.Number(request.To) is not string number) return ApiResponse<OutboundSmsDto>.Fail(SmsMessages.NumberInvalid);

        var company = await _texts.CompanyNameAsync(companyId, cancellationToken);
        var sms = await _texts.QueueAsync(companyId, SmsKind.Test, number, null, SmsMessages.TestTitle,
            string.Format(SmsMessages.TestBodyFormat, company), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<OutboundSmsDto>.Success(OutboundSmsDto.From(sms), string.Format(SmsMessages.TestQueuedFormat, number));
    }

    public async Task<ApiResponse<OutboundSmsPageDto>> Handle(GetSmsLogQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<OutboundSmsPageDto>.Fail(SmsMessages.NoCompany);
        var (items, total) = await _outbox.GetPagedAsync(companyId, request.Status, request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<OutboundSmsPageDto>.Success(new OutboundSmsPageDto(items.Select(OutboundSmsDto.From).ToList(), total,
            request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse<OutboundSmsDto>> Handle(RetrySmsCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<OutboundSmsDto>.Fail(SmsMessages.NoCompany);
        var sms = await _outbox.GetForCompanyAsync(request.Id, companyId, cancellationToken);
        if (sms == null) return ApiResponse<OutboundSmsDto>.Fail(SmsMessages.NotFound);
        if (!sms.Retry(_clock.UtcNow)) return ApiResponse<OutboundSmsDto>.Fail(SmsMessages.CannotRetry);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<OutboundSmsDto>.Success(OutboundSmsDto.From(sms), SmsMessages.Retried);
    }
}
