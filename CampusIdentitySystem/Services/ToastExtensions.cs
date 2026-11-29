using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace CampusIdentitySystem.Services;

/// <summary>
/// Келесі бетте көрсетілетін toast хабарламалары (Post/Redirect/Get үлгісі үшін TempData арқылы).
/// </summary>
public static class ToastExtensions
{
    public const string SuccessKey = "Toast.Success";
    public const string ErrorKey = "Toast.Error";

    public static void ToastSuccess(this ITempDataDictionary tempData, string message) => tempData[SuccessKey] = message;

    public static void ToastError(this ITempDataDictionary tempData, string message) => tempData[ErrorKey] = message;
}
