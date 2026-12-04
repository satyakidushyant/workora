using Workora.Application.Common.Models;

namespace Workora.Application.Features.Policies.DTOs;

/// <summary>A policy version's file, opened for download.</summary>
public sealed record PolicyFile(Stream Content, string FileName, string ContentType) : IFileContent;
