namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for asset.</summary>
public static class AssetMessages
{
    public const string Created = "Asset created successfully.";
    public const string Updated = "Asset details updated successfully.";
    public const string Assigned = "Asset assigned to employee.";
    public const string Returned = "Asset returned successfully.";
    public const string NotFound = "Asset not found.";
    public const string NotAssigned = "No active assignment found for this asset.";
    public const string SentToRepair = "Asset sent for repair.";
    public const string BackFromRepair = "Asset is back from repair.";
    public const string Retired = "Asset retired.";
    public const string TagTaken = "Another asset already has this tag.";
    public const string PurchaseDateCannotBeInFuture = "The purchase date cannot be in the future.";
    public const string ThisAssetIsWithTakeItFormat = "This asset is with {0}. Take it back first.";
    public const string ThisAssetIsInRepair = "This asset is in repair.";
    public const string ThisAssetIsRetired = "This asset is retired.";
    public const string ChooseEmployeeOfThisCompany = "Choose an employee of this company.";
    public const string ThatEmployeeHasLeft = "That employee has left.";
    public const string DateCannotBeInFuture = "The date cannot be in the future.";
    public const string ThatIsBeforeTheyJoinedFormat = "That is before they joined ({0:dd MMM yyyy}).";
    public const string AssetCameBackOnPickThatFormat = "The asset came back on {0:dd MMM yyyy}; pick that day or later.";
    public const string ItWasHandedOverOnPickFormat = "It was handed over on {0:dd MMM yyyy}; pick that day or later.";
    public const string EnterName = "Enter a name.";
    public const string EnterAssetTag = "Enter the asset tag.";
    public const string UseLettersDigitsDotsDashesOr = "Use letters, digits, dots, dashes or slashes.";
    public const string EnterCategory = "Enter a category.";
    public const string EnterCostBetween0And10 = "Enter a cost between 0 and 10,00,00,000.";
    public const string ChooseEmployee = "Choose an employee.";
    public const string EnterDate = "Enter the date.";
    public const string SayWhatNeedsRepairing = "Say what needs repairing.";
    public const string OnlyAvailableAssetCanBeAssigned = "Only an available asset can be assigned.";
    public const string AssetIsNotWithAnyone = "The asset is not with anyone.";
    public const string OnlyAvailableAssetCanBeSent = "Only an available asset can be sent for repair; take it back first.";
    public const string AssetIsNotInRepair = "The asset is not in repair.";
    public const string TakeAssetBackBeforeRetiringIt = "Take the asset back before retiring it.";
    public const string AssetIsAlreadyRetired = "The asset is already retired.";
    public const string SayWhatIsWrong = "Say what is wrong with it.";
    public const string ItWentForRepairOnPickFormat = "It went for repair on {0:dd MMM yyyy}; pick that day or later.";
    public const string ItCameBackFromRepairOnPickFormat = "It came back from repair on {0:dd MMM yyyy}; pick that day or later.";
    public const string EnterYearBetween2000And2100 = "Enter a year between 2000 and 2100.";
}
