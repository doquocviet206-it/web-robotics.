namespace web_robotics.Models;

public record LabNavigation(string SiteName, string Controller, bool IsHome,
    (string? AccountPath, string? AccountLabel, bool SignedIn, bool HasAvatar) Account, bool ShowChat);
