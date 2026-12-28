using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Handlers;

/// <summary>Handler for checking in and out of client visits and storing the phone's locations. Always the signed-in employee's own.</summary>
public class FieldCommandHandlers :
    IRequestHandler<CheckInCommand, ApiResponse<FieldVisitDto>>,
    IRequestHandler<CheckOutCommand, ApiResponse<FieldVisitDto>>,
    IRequestHandler<RecordPingsCommand, ApiResponse<FieldPingResultDto>>
{
    private readonly IFieldVisitRepository _visits;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public FieldCommandHandlers(IFieldVisitRepository visits, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork, IDateTimeProvider clock, IEntityIdResolver ids)
    {
        _ids = ids;
        _visits = visits;
        _self = self;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>Kilometres from the last check-out today (or the start of the day) to here, along today's locations.</summary>
    private async Task<decimal> KmSinceLastStopAsync(Employee employee, GeoPoint here, CancellationToken cancellationToken)
    {
        var (dayStart, _) = FieldDay.Bounds(FieldDay.Today(here.At));
        var today = await _visits.GetVisitsAsync(employee.CompanyId, null, employee.Id, dayStart, here.At, cancellationToken);
        var lastStop = today.Where(v => v.CheckOutTime.HasValue).OrderBy(v => v.CheckOutTime).LastOrDefault();
        var since = lastStop?.CheckOutTime ?? dayStart;
        var pings = await _visits.GetPingsAsync(employee.CompanyId, null, employee.Id, since, here.At, cancellationToken);

        var points = FieldDayBuilder.Points(Array.Empty<FieldVisit>(), pings);
        if (lastStop?.CheckOutLatitude != null && lastStop.CheckOutLongitude != null)
            points.Insert(0, new GeoPoint(lastStop.CheckOutLatitude.Value, lastStop.CheckOutLongitude.Value, lastStop.CheckOutTime!.Value, null, FieldPointKind.CheckOut));
        points.Add(here);
        return FieldRoute.RouteKm(points);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldVisitDto>> Handle(CheckInCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null) return ApiResponse<FieldVisitDto>.Fail(error!);

        var open = await _visits.GetOpenVisitAsync(employee.Id, cancellationToken);
        if (open != null) return ApiResponse<FieldVisitDto>.Fail(string.Format(FieldTrackingMessages.VisitAlreadyOpenFormat, open.ClientName));

        var now = _clock.UtcNow;
        var here = new GeoPoint(request.Latitude, request.Longitude, now, request.AccuracyMeters > 0 ? (double)request.AccuracyMeters : null, FieldPointKind.CheckIn);
        var km = await KmSinceLastStopAsync(employee, here, cancellationToken);
        var visit = FieldVisit.CheckIn(employee.CompanyId, employee.Id, request.ClientName, request.Purpose, request.Latitude, request.Longitude,
            string.IsNullOrWhiteSpace(request.Address) ? null : request.Address, now, km);
        await _visits.AddAsync(visit, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<FieldVisitDto>.Success(FieldVisitDto.From((await _visits.GetDetailAsync(visit.Id, cancellationToken))!), FieldTrackingMessages.CheckedIn);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldVisitDto>> Handle(CheckOutCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null) return ApiResponse<FieldVisitDto>.Fail(error!);

        var visit = await _visits.GetDetailAsync(await _ids.IdOrNoMatchAsync<FieldVisit>(request.Id, cancellationToken), cancellationToken);
        if (visit == null) return ApiResponse<FieldVisitDto>.Fail(FieldTrackingMessages.VisitNotFound);
        if (visit.EmployeeId != employee.Id) return ApiResponse<FieldVisitDto>.Fail(FieldTrackingMessages.NotYourVisit);
        if (!visit.IsOpen) return ApiResponse<FieldVisitDto>.Fail(FieldTrackingMessages.AlreadyCheckedOut);

        visit.CheckOut(request.Latitude, request.Longitude, request.Notes, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<FieldVisitDto>.Success(FieldVisitDto.From(visit), FieldTrackingMessages.CheckedOut);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldPingResultDto>> Handle(RecordPingsCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null) return ApiResponse<FieldPingResultDto>.Fail(error!);

        var now = _clock.UtcNow;
        var oldest = now.AddHours(-FieldLimits.MaxPingAgeHours);
        var latest = now.AddMinutes(FieldLimits.MaxClockAheadMinutes);
        var pings = request.Pings
            .Select(p => (Input: p, At: p.RecordedAt ?? now))
            .Where(p => p.At >= oldest && p.At <= latest)
            .Select(p => FieldGpsPing.Create(employee.CompanyId, employee.Id, p.Input.Latitude, p.Input.Longitude, p.At > now ? now : p.At,
                p.Input.AccuracyMeters ?? 0, p.Input.BatteryPercentage))
            .ToList();
        if (pings.Count > 0)
        {
            await _visits.AddPingsAsync(pings, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return ApiResponse<FieldPingResultDto>.Success(new FieldPingResultDto(pings.Count, request.Pings.Count - pings.Count), FieldTrackingMessages.PingsRecorded);
    }
}
