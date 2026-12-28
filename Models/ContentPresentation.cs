namespace web_robotics.Models;

public record ContentCredit(string? Author, string? JobTitle, string? Organization, string? LiveAuthorField = null);
public record RelatedDocumentLink(string? Url, bool Live = false);
