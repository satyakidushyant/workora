namespace Workora.Domain.Enums;

/// <summary>The cities where half the basic counts for the HRA exemption; anywhere else it is 40%.</summary>
public enum RentCity
{
    /// <summary>Delhi (not Noida, Gurugram, Ghaziabad or Faridabad).</summary>
    Delhi = 1,

    /// <summary>Mumbai.</summary>
    Mumbai = 2,

    /// <summary>Kolkata.</summary>
    Kolkata = 3,

    /// <summary>Chennai.</summary>
    Chennai = 4,

    /// <summary>Bengaluru, from the tax year 2026-27.</summary>
    Bengaluru = 5,

    /// <summary>Hyderabad, from the tax year 2026-27.</summary>
    Hyderabad = 6,

    /// <summary>Pune, from the tax year 2026-27.</summary>
    Pune = 7,

    /// <summary>Ahmedabad, from the tax year 2026-27.</summary>
    Ahmedabad = 8
}
