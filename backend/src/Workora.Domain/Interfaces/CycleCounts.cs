namespace Workora.Domain.Interfaces;

/// <summary>Reviews by status in one cycle.</summary>
public record CycleCounts(int Total, int SelfReview, int ManagerReview, int ReadyToFinalize, int Finalized);
