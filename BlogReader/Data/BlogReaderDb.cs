using BlogReader.DataModels;
using BlogReader.DataModels.Enums;
using Dapper;
using Microsoft.Data.Sqlite;
using Serilog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace BlogReader.Data
{
    public sealed class BlogReaderDb
    {
        public string DataItemsFolderPath { get; }
        public string DatabasePath { get; }
        public string SourceUploadsFolderPath { get; }

        public BlogReaderDb()
        {
            DataItemsFolderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DataItems");
            DatabasePath = Path.Combine(DataItemsFolderPath, "BlogReader.db");
            SourceUploadsFolderPath = Path.Combine(DataItemsFolderPath, "BlogPostItemSourceUploads");
            Initialize();
        }

        public List<BlogPostItem> GetAllBlogPostItems()
        {
            using (var connection = OpenConnection())
            {
                return connection.Query<BlogPostItemRow>(
                    @"SELECT Id, Title, Summary, Content, Date, ImageLink, Link, SourceId, Author,
                             MarkedAsWatchLater, IsVisited, MarkedAsIrrelevant, IsDeleted,
                             DateCreated, DateModified
                      FROM BlogPostItems")
                    .Select(MapBlogPostItem)
                    .ToList();
            }
        }

        public void UpsertBlogPostItem(BlogPostItem item)
        {
            UpsertBlogPostItems(new[] { item });
        }

        public void UpsertBlogPostItems(IEnumerable<BlogPostItem> items)
        {
            var list = items?.Where(item => item != null).ToList();
            if (list == null || list.Count == 0)
            {
                return;
            }

            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                connection.Execute(BlogPostUpsertSql, list.Select(ToBlogPostParameters), transaction);
                transaction.Commit();
            }
        }

        public void MarkBlogPostItemDeleted(string id, DateTime modified)
        {
            using (var connection = OpenConnection())
            {
                connection.Execute(
                    @"UPDATE BlogPostItems
                      SET IsDeleted = 1, DateModified = @DateModified
                      WHERE Id = @Id",
                    new { Id = id, DateModified = FormatDate(modified) });
            }
        }

        public void MarkAllBlogPostItemsDeleted(DateTime modified)
        {
            using (var connection = OpenConnection())
            {
                connection.Execute(
                    @"UPDATE BlogPostItems
                      SET IsDeleted = 1, DateModified = @DateModified",
                    new { DateModified = FormatDate(modified) });
            }
        }

        public List<BlogPostItemSource> GetAllBlogPostItemSources()
        {
            using (var connection = OpenConnection())
            {
                return connection.Query<BlogPostItemSourceRow>(
                    @"SELECT Id, SourceName, SourceUrl, ImageName, ImagePath, Active, ContentModelId,
                             DateCreated, DateModified
                      FROM BlogPostItemSources")
                    .Select(MapBlogPostItemSource)
                    .ToList();
            }
        }

        public void UpsertBlogPostItemSource(BlogPostItemSource source)
        {
            if (source == null)
            {
                return;
            }

            using (var connection = OpenConnection())
            {
                connection.Execute(BlogPostSourceUpsertSql, ToSourceParameters(source));
            }
        }

        public void DeleteBlogPostItemSource(string id)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                connection.Execute(
                    "DELETE FROM HiddenAuthors WHERE SourceId = @Id",
                    new { Id = id },
                    transaction);
                connection.Execute(
                    "DELETE FROM FavoriteAuthors WHERE SourceId = @Id",
                    new { Id = id },
                    transaction);
                connection.Execute(
                    "DELETE FROM BlogPostItemSources WHERE Id = @Id",
                    new { Id = id },
                    transaction);
                transaction.Commit();
            }
        }

        public List<HiddenAuthor> GetAllHiddenAuthors()
        {
            using (var connection = OpenConnection())
            {
                return connection.Query<HiddenAuthorRow>(
                    @"SELECT Id, SourceId, Name, NormalizedName, DateCreated
                      FROM HiddenAuthors")
                    .Select(MapHiddenAuthor)
                    .ToList();
            }
        }

        public void InsertHiddenAuthor(HiddenAuthor hiddenAuthor)
        {
            if (hiddenAuthor == null)
            {
                return;
            }

            using (var connection = OpenConnection())
            {
                connection.Execute(
                    @"INSERT INTO HiddenAuthors (Id, SourceId, Name, NormalizedName, DateCreated)
                      VALUES (@Id, @SourceId, @Name, @NormalizedName, @DateCreated)
                      ON CONFLICT(SourceId, NormalizedName) DO NOTHING",
                    new
                    {
                        hiddenAuthor.Id,
                        hiddenAuthor.SourceId,
                        hiddenAuthor.Name,
                        hiddenAuthor.NormalizedName,
                        DateCreated = FormatDate(hiddenAuthor.DateCreated)
                    });
            }
        }

        public void DeleteHiddenAuthor(string id)
        {
            using (var connection = OpenConnection())
            {
                connection.Execute(
                    "DELETE FROM HiddenAuthors WHERE Id = @Id",
                    new { Id = id });
            }
        }

        public List<FavoriteAuthor> GetAllFavoriteAuthors()
        {
            try
            {
                using (var connection = OpenConnection())
                {
                    return connection.Query<FavoriteAuthorRow>(
                        @"SELECT Id, SourceId, Name, NormalizedName, DateCreated
                      FROM FavoriteAuthors")
                        .Select(MapFavoriteAuthor)
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                Log.Information("GetAllFavoriteAuthors Failed!", ex);
            }

            return new List<FavoriteAuthor>();
        }

        public void InsertFavoriteAuthor(FavoriteAuthor favoriteAuthor)
        {
            try
            {
                if (favoriteAuthor == null)
                {
                    return;
                }

                using (var connection = OpenConnection())
                {
                    connection.Execute(
                        @"INSERT INTO FavoriteAuthors (Id, SourceId, Name, NormalizedName, DateCreated)
                          VALUES (@Id, @SourceId, @Name, @NormalizedName, @DateCreated)
                          ON CONFLICT(SourceId, NormalizedName) DO NOTHING",
                        new
                        {
                            favoriteAuthor.Id,
                            favoriteAuthor.SourceId,
                            favoriteAuthor.Name,
                            favoriteAuthor.NormalizedName,
                            DateCreated = FormatDate(favoriteAuthor.DateCreated)
                        });
                }
            }
            catch (Exception ex) 
            {
                Log.Information("InsertFavoriteAuthor Failed!", ex);
            }
        }

        public void DeleteFavoriteAuthor(string id)
        {
            try
            {
                using (var connection = OpenConnection())
                {
                    connection.Execute(
                        "DELETE FROM FavoriteAuthors WHERE Id = @Id",
                        new { Id = id });
                }
            }
            catch (Exception ex)
            {
                Log.Information("DeleteFavoriteAuthor Failed!", ex);
            }
        }

        public void DeleteRssContentModelAndClearSources(string modelId, DateTime modified)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                connection.Execute(
                    "DELETE FROM RssContentModels WHERE Id = @Id",
                    new { Id = modelId },
                    transaction);
                connection.Execute(
                    @"UPDATE BlogPostItemSources
                      SET ContentModelId = NULL, DateModified = @DateModified
                      WHERE ContentModelId = @Id",
                    new { Id = modelId, DateModified = FormatDate(modified) },
                    transaction);
                transaction.Commit();
            }
        }

        public List<RssContentModel> GetAllRssContentModels()
        {
            using (var connection = OpenConnection())
            {
                return connection.Query<RssContentModelRow>(
                    @"SELECT Id, ModelName, ContentType, ItemContainerTag, TitleTag, SummaryTag, ContentTag,
                             DateTag, AuthorTag, ItemLinkTag, ItemImageTag, DateCreated, DateModified
                      FROM RssContentModels")
                    .Select(MapRssContentModel)
                    .ToList();
            }
        }

        public void UpsertRssContentModel(RssContentModel model)
        {
            if (model == null)
            {
                return;
            }

            using (var connection = OpenConnection())
            {
                connection.Execute(RssContentModelUpsertSql, ToRssContentModelParameters(model));
            }
        }

        public List<Notification> GetAllNotifications()
        {
            using (var connection = OpenConnection())
            {
                return connection.Query<NotificationRow>(
                    @"SELECT Id, Message, Exception, MessageType, DateCreated, DateModified
                      FROM Notifications")
                    .Select(MapNotification)
                    .ToList();
            }
        }

        public void InsertNotification(Notification notification)
        {
            if (notification == null)
            {
                return;
            }

            using (var connection = OpenConnection())
            {
                connection.Execute(NotificationInsertSql, ToNotificationParameters(notification));
            }
        }

        public void ClearNotifications()
        {
            using (var connection = OpenConnection())
            {
                connection.Execute("DELETE FROM Notifications");
            }
        }

        private void Initialize()
        {
            Directory.CreateDirectory(DataItemsFolderPath);
            Directory.CreateDirectory(SourceUploadsFolderPath);
            EnsureSchema();
            Log.Information("SQLite database ready at {DatabasePath}", DatabasePath);
        }

        private SqliteConnection OpenConnection()
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                DefaultTimeout = 5
            };

            var connection = new SqliteConnection(builder.ConnectionString);
            connection.Open();

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA journal_mode=WAL;";
                command.ExecuteScalar();
            }

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA foreign_keys=ON;";
                command.ExecuteNonQuery();
            }

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA busy_timeout=5000;";
                command.ExecuteNonQuery();
            }

            return connection;
        }

        private void EnsureSchema()
        {
            using (var connection = OpenConnection())
            {
                connection.Execute(SchemaSql);
            }
        }

        private string? ToStoredImagePath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return path;
            }

            string normalized = StripFileUriPrefix(path);

            try
            {
                string fullPath = Path.GetFullPath(normalized);
                string root = Path.GetFullPath(DataItemsFolderPath);
                string rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;

                if (fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase))
                {
                    return Path.GetRelativePath(root, fullPath);
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Could not relativize image path {Path}", path);
            }

            return normalized;
        }

        private string? ToRuntimeImagePath(string? storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath))
            {
                return storedPath;
            }

            string normalized = StripFileUriPrefix(storedPath);
            if (Path.IsPathRooted(normalized))
            {
                return normalized;
            }

            return Path.GetFullPath(Path.Combine(DataItemsFolderPath, normalized));
        }

        private static string StripFileUriPrefix(string path)
        {
            const string filePrefix = "file:///";
            if (path.StartsWith(filePrefix, StringComparison.OrdinalIgnoreCase))
            {
                return path.Substring(filePrefix.Length);
            }

            return path;
        }

        private object ToBlogPostParameters(BlogPostItem item)
        {
            return new
            {
                item.Id,
                item.Title,
                item.Summary,
                item.Content,
                Date = FormatDate(item.Date),
                item.ImageLink,
                item.Link,
                item.SourceId,
                item.Author,
                MarkedAsWatchLater = item.MarkedAsWatchLater ? 1 : 0,
                IsVisited = item.IsVisited ? 1 : 0,
                MarkedAsIrrelevant = item.MarkedAsIrrelevant ? 1 : 0,
                IsDeleted = item.IsDeleted ? 1 : 0,
                DateCreated = FormatDate(item.DateCreated),
                DateModified = FormatDate(item.DateModified)
            };
        }

        private object ToSourceParameters(BlogPostItemSource source)
        {
            return new
            {
                source.Id,
                source.SourceName,
                source.SourceUrl,
                source.ImageName,
                ImagePath = ToStoredImagePath(source.ImagePath),
                Active = source.Active ? 1 : 0,
                source.ContentModelId,
                DateCreated = FormatDate(source.DateCreated),
                DateModified = FormatDate(source.DateModified)
            };
        }

        private static object ToRssContentModelParameters(RssContentModel model)
        {
            return new
            {
                model.Id,
                model.ModelName,
                ContentType = (int)model.ContentType,
                model.ItemContainerTag,
                model.TitleTag,
                model.SummaryTag,
                model.ContentTag,
                model.DateTag,
                model.AuthorTag,
                model.ItemLinkTag,
                model.ItemImageTag,
                DateCreated = FormatDate(model.DateCreated),
                DateModified = FormatDate(model.DateModified)
            };
        }

        private static object ToNotificationParameters(Notification notification)
        {
            return new
            {
                notification.Id,
                notification.Message,
                notification.Exception,
                MessageType = (int)notification.MessageType,
                DateCreated = FormatDate(notification.DateCreated),
                DateModified = FormatDate(notification.DateModified)
            };
        }

        private BlogPostItem MapBlogPostItem(BlogPostItemRow row)
        {
            return new BlogPostItem
            {
                Id = row.Id,
                Title = row.Title!,
                Summary = row.Summary!,
                Content = row.Content!,
                Date = ParseDate(row.Date),
                ImageLink = row.ImageLink!,
                Link = row.Link!,
                SourceId = row.SourceId!,
                Author = row.Author!,
                MarkedAsWatchLater = row.MarkedAsWatchLater != 0,
                IsVisited = row.IsVisited != 0,
                MarkedAsIrrelevant = row.MarkedAsIrrelevant != 0,
                IsDeleted = row.IsDeleted != 0,
                DateCreated = ParseDate(row.DateCreated),
                DateModified = ParseDate(row.DateModified)
            };
        }

        private BlogPostItemSource MapBlogPostItemSource(BlogPostItemSourceRow row)
        {
            return new BlogPostItemSource
            {
                Id = row.Id,
                SourceName = row.SourceName!,
                SourceUrl = row.SourceUrl!,
                ImageName = row.ImageName!,
                ImagePath = ToRuntimeImagePath(row.ImagePath)!,
                Active = row.Active != 0,
                ContentModelId = row.ContentModelId!,
                DateCreated = ParseDate(row.DateCreated),
                DateModified = ParseDate(row.DateModified)
            };
        }

        private static RssContentModel MapRssContentModel(RssContentModelRow row)
        {
            return new RssContentModel
            {
                Id = row.Id,
                ModelName = row.ModelName!,
                ContentType = (ContentType)row.ContentType,
                ItemContainerTag = row.ItemContainerTag!,
                TitleTag = row.TitleTag!,
                SummaryTag = row.SummaryTag!,
                ContentTag = row.ContentTag!,
                DateTag = row.DateTag!,
                AuthorTag = row.AuthorTag!,
                ItemLinkTag = row.ItemLinkTag!,
                ItemImageTag = row.ItemImageTag!,
                DateCreated = ParseDate(row.DateCreated),
                DateModified = ParseDate(row.DateModified)
            };
        }

        private static FavoriteAuthor MapFavoriteAuthor(FavoriteAuthorRow row)
        {
            return new FavoriteAuthor
            {
                Id = row.Id,
                SourceId = row.SourceId ?? string.Empty,
                Name = row.Name ?? string.Empty,
                NormalizedName = row.NormalizedName ?? string.Empty,
                DateCreated = ParseDate(row.DateCreated)
            };
        }

        private static HiddenAuthor MapHiddenAuthor(HiddenAuthorRow row)
        {
            return new HiddenAuthor
            {
                Id = row.Id,
                SourceId = row.SourceId ?? string.Empty,
                Name = row.Name ?? string.Empty,
                NormalizedName = row.NormalizedName ?? string.Empty,
                DateCreated = ParseDate(row.DateCreated)
            };
        }

        private static Notification MapNotification(NotificationRow row)
        {
            return new Notification
            {
                Id = row.Id,
                Message = row.Message!,
                Exception = row.Exception!,
                MessageType = (MessageType)row.MessageType,
                DateCreated = ParseDate(row.DateCreated),
                DateModified = ParseDate(row.DateModified)
            };
        }

        private static string? FormatDate(DateTime? value)
        {
            return value?.ToString("o", CultureInfo.InvariantCulture);
        }

        private static DateTime? ParseDate(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
            {
                return parsed;
            }

            return null;
        }

        private const string BlogPostUpsertSql = @"
INSERT INTO BlogPostItems (
    Id, Title, Summary, Content, Date, ImageLink, Link, SourceId, Author,
    MarkedAsWatchLater, IsVisited, MarkedAsIrrelevant, IsDeleted, DateCreated, DateModified)
VALUES (
    @Id, @Title, @Summary, @Content, @Date, @ImageLink, @Link, @SourceId, @Author,
    @MarkedAsWatchLater, @IsVisited, @MarkedAsIrrelevant, @IsDeleted, @DateCreated, @DateModified)
ON CONFLICT(Id) DO UPDATE SET
    Title = excluded.Title,
    Summary = excluded.Summary,
    Content = excluded.Content,
    Date = excluded.Date,
    ImageLink = excluded.ImageLink,
    Link = excluded.Link,
    SourceId = excluded.SourceId,
    Author = excluded.Author,
    MarkedAsWatchLater = excluded.MarkedAsWatchLater,
    IsVisited = excluded.IsVisited,
    MarkedAsIrrelevant = excluded.MarkedAsIrrelevant,
    IsDeleted = excluded.IsDeleted,
    DateCreated = excluded.DateCreated,
    DateModified = excluded.DateModified;";

        private const string BlogPostSourceUpsertSql = @"
INSERT INTO BlogPostItemSources (
    Id, SourceName, SourceUrl, ImageName, ImagePath, Active, ContentModelId, DateCreated, DateModified)
VALUES (
    @Id, @SourceName, @SourceUrl, @ImageName, @ImagePath, @Active, @ContentModelId, @DateCreated, @DateModified)
ON CONFLICT(Id) DO UPDATE SET
    SourceName = excluded.SourceName,
    SourceUrl = excluded.SourceUrl,
    ImageName = excluded.ImageName,
    ImagePath = excluded.ImagePath,
    Active = excluded.Active,
    ContentModelId = excluded.ContentModelId,
    DateCreated = excluded.DateCreated,
    DateModified = excluded.DateModified;";

        private const string RssContentModelUpsertSql = @"
INSERT INTO RssContentModels (
    Id, ModelName, ContentType, ItemContainerTag, TitleTag, SummaryTag, ContentTag,
    DateTag, AuthorTag, ItemLinkTag, ItemImageTag, DateCreated, DateModified)
VALUES (
    @Id, @ModelName, @ContentType, @ItemContainerTag, @TitleTag, @SummaryTag, @ContentTag,
    @DateTag, @AuthorTag, @ItemLinkTag, @ItemImageTag, @DateCreated, @DateModified)
ON CONFLICT(Id) DO UPDATE SET
    ModelName = excluded.ModelName,
    ContentType = excluded.ContentType,
    ItemContainerTag = excluded.ItemContainerTag,
    TitleTag = excluded.TitleTag,
    SummaryTag = excluded.SummaryTag,
    ContentTag = excluded.ContentTag,
    DateTag = excluded.DateTag,
    AuthorTag = excluded.AuthorTag,
    ItemLinkTag = excluded.ItemLinkTag,
    ItemImageTag = excluded.ItemImageTag,
    DateCreated = excluded.DateCreated,
    DateModified = excluded.DateModified;";

        private const string NotificationInsertSql = @"
INSERT INTO Notifications (Id, Message, Exception, MessageType, DateCreated, DateModified)
VALUES (@Id, @Message, @Exception, @MessageType, @DateCreated, @DateModified)
ON CONFLICT(Id) DO UPDATE SET
    Message = excluded.Message,
    Exception = excluded.Exception,
    MessageType = excluded.MessageType,
    DateCreated = excluded.DateCreated,
    DateModified = excluded.DateModified;";

        private const string SchemaSql = @"
CREATE TABLE IF NOT EXISTS BlogPostItems (
    Id TEXT PRIMARY KEY,
    Title TEXT,
    Summary TEXT,
    Content TEXT,
    Date TEXT,
    ImageLink TEXT,
    Link TEXT,
    SourceId TEXT,
    Author TEXT,
    MarkedAsWatchLater INTEGER NOT NULL DEFAULT 0,
    IsVisited INTEGER NOT NULL DEFAULT 0,
    MarkedAsIrrelevant INTEGER NOT NULL DEFAULT 0,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    DateCreated TEXT,
    DateModified TEXT
);

CREATE INDEX IF NOT EXISTS IX_BlogPostItems_SourceId_Title ON BlogPostItems(SourceId, Title);
CREATE INDEX IF NOT EXISTS IX_BlogPostItems_IsDeleted ON BlogPostItems(IsDeleted);

CREATE TABLE IF NOT EXISTS BlogPostItemSources (
    Id TEXT PRIMARY KEY,
    SourceName TEXT,
    SourceUrl TEXT,
    ImageName TEXT,
    ImagePath TEXT,
    Active INTEGER NOT NULL DEFAULT 0,
    ContentModelId TEXT,
    DateCreated TEXT,
    DateModified TEXT
);

CREATE TABLE IF NOT EXISTS RssContentModels (
    Id TEXT PRIMARY KEY,
    ModelName TEXT,
    ContentType INTEGER NOT NULL DEFAULT 0,
    ItemContainerTag TEXT,
    TitleTag TEXT,
    SummaryTag TEXT,
    ContentTag TEXT,
    DateTag TEXT,
    AuthorTag TEXT,
    ItemLinkTag TEXT,
    ItemImageTag TEXT,
    DateCreated TEXT,
    DateModified TEXT
);

CREATE TABLE IF NOT EXISTS Notifications (
    Id TEXT PRIMARY KEY,
    Message TEXT,
    Exception TEXT,
    MessageType INTEGER NOT NULL DEFAULT 0,
    DateCreated TEXT,
    DateModified TEXT
);

CREATE INDEX IF NOT EXISTS IX_Notifications_DateCreated ON Notifications(DateCreated);

CREATE TABLE IF NOT EXISTS HiddenAuthors (
    Id TEXT PRIMARY KEY,
    SourceId TEXT NOT NULL,
    Name TEXT NOT NULL,
    NormalizedName TEXT NOT NULL,
    DateCreated TEXT
);

CREATE UNIQUE INDEX IF NOT EXISTS UX_HiddenAuthors_SourceId_NormalizedName
    ON HiddenAuthors(SourceId, NormalizedName);

CREATE TABLE IF NOT EXISTS FavoriteAuthors (
    Id TEXT PRIMARY KEY,
    SourceId TEXT NOT NULL,
    Name TEXT NOT NULL,
    NormalizedName TEXT NOT NULL,
    DateCreated TEXT
);

CREATE UNIQUE INDEX IF NOT EXISTS UX_FavoriteAuthors_SourceId_NormalizedName
    ON FavoriteAuthors(SourceId, NormalizedName);";

        private sealed class BlogPostItemRow
        {
            public string Id { get; set; } = string.Empty;
            public string? Title { get; set; }
            public string? Summary { get; set; }
            public string? Content { get; set; }
            public string? Date { get; set; }
            public string? ImageLink { get; set; }
            public string? Link { get; set; }
            public string? SourceId { get; set; }
            public string? Author { get; set; }
            public long MarkedAsWatchLater { get; set; }
            public long IsVisited { get; set; }
            public long MarkedAsIrrelevant { get; set; }
            public long IsDeleted { get; set; }
            public string? DateCreated { get; set; }
            public string? DateModified { get; set; }
        }

        private sealed class BlogPostItemSourceRow
        {
            public string Id { get; set; } = string.Empty;
            public string? SourceName { get; set; }
            public string? SourceUrl { get; set; }
            public string? ImageName { get; set; }
            public string? ImagePath { get; set; }
            public long Active { get; set; }
            public string? ContentModelId { get; set; }
            public string? DateCreated { get; set; }
            public string? DateModified { get; set; }
        }

        private sealed class RssContentModelRow
        {
            public string Id { get; set; } = string.Empty;
            public string? ModelName { get; set; }
            public long ContentType { get; set; }
            public string? ItemContainerTag { get; set; }
            public string? TitleTag { get; set; }
            public string? SummaryTag { get; set; }
            public string? ContentTag { get; set; }
            public string? DateTag { get; set; }
            public string? AuthorTag { get; set; }
            public string? ItemLinkTag { get; set; }
            public string? ItemImageTag { get; set; }
            public string? DateCreated { get; set; }
            public string? DateModified { get; set; }
        }

        private sealed class FavoriteAuthorRow
        {
            public string Id { get; set; } = string.Empty;
            public string? SourceId { get; set; }
            public string? Name { get; set; }
            public string? NormalizedName { get; set; }
            public string? DateCreated { get; set; }
        }

        private sealed class HiddenAuthorRow
        {
            public string Id { get; set; } = string.Empty;
            public string? SourceId { get; set; }
            public string? Name { get; set; }
            public string? NormalizedName { get; set; }
            public string? DateCreated { get; set; }
        }

        private sealed class NotificationRow
        {
            public string Id { get; set; } = string.Empty;
            public string? Message { get; set; }
            public string? Exception { get; set; }
            public long MessageType { get; set; }
            public string? DateCreated { get; set; }
            public string? DateModified { get; set; }
        }
    }
}
