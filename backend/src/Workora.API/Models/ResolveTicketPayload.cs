using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace Workora.API.Models;

/// <summary>
/// Payload for resolving a ticket.
/// </summary>
public record ResolveTicketPayload(string ResolutionNotes);
