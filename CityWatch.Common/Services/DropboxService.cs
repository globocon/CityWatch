using CityWatch.Common.Models;
using Dropbox.Api;
using Dropbox.Api.Common;
using Dropbox.Api.Files;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CityWatch.Common.Services
{
    public interface IDropboxService
    {
        Task<bool> Upload(DropboxSettings settings, string fileToUpload, string dbxFilePath);

        Task<bool> Download(DropboxSettings settings, string downloadToFolder, string[] filesToDownload);

        Task<byte[]> DownloadAsBytes(DropboxSettings settings, string fileToDownload);

        Task<bool> CreateFolder(DropboxSettings settings, string newfolderNameIncludingPath);
    }

    public class DropboxService : IDropboxService
    {
        // Files up to this size go up in one request; bigger files go up in chunks of this size.
        private const int UploadChunkSize = 4 * 1024 * 1024;

        // Signed-in Dropbox member client, kept between uploads so each file does not
        // repeat the team sign-in, members list and account lookups.
        private static readonly ConcurrentDictionary<string, DropboxClient> _memberClients = new();
        private static readonly SemaphoreSlim _memberClientLock = new(1, 1);

        public async Task<bool> Upload(DropboxSettings settings, string fileToUpload, string dbxFilePath)
        {
            var key = MemberClientKey(settings);
            var dbx = await GetMemberClient(settings, key);
            if (dbx == null)
                return false;

            try
            {
                await UploadFile(dbx, fileToUpload, dbxFilePath);
                return true;
            }
            catch
            {
                // Drop the cached client so the next upload signs in again (expired token, member change, broken connection).
                _memberClients.TryRemove(key, out _);
                throw;
            }
        }

        private static string MemberClientKey(DropboxSettings settings) =>
            string.Join("|", settings.AppKey, settings.AccessToken, settings.RefreshToken, settings.UserEmail);

        /// <summary>
        /// Returns a client for the configured team member, rooted at the team namespace.
        /// Returns null if the member is not found in the team.
        /// </summary>
        private static async Task<DropboxClient> GetMemberClient(DropboxSettings settings, string key)
        {
            if (_memberClients.TryGetValue(key, out var cached))
                return cached;

            await _memberClientLock.WaitAsync();
            try
            {
                if (_memberClients.TryGetValue(key, out cached))
                    return cached;

                var dbxTeam = new DropboxTeamClient(settings.AccessToken, settings.RefreshToken, settings.AppKey, settings.AppSecret, new DropboxClientConfig());
                var team = await dbxTeam.Team.MembersListAsync();
                var cwsMember = team.Members.SingleOrDefault(z => z.Profile.Email == settings.UserEmail);
                if (cwsMember == null)
                {
                    dbxTeam.Dispose();
                    return null;
                }

                var dbx = dbxTeam.AsMember(cwsMember.Profile.TeamMemberId);
                var account = await dbx.Users.GetCurrentAccountAsync();
                var rooted = dbx.WithPathRoot(new PathRoot.NamespaceId(account.RootInfo.RootNamespaceId));

                _memberClients[key] = rooted;
                return rooted;
            }
            finally
            {
                _memberClientLock.Release();
            }
        }

        private static async Task UploadFile(DropboxClient client, string srcFilePath, string destFilePath)
        {
            var bytes = await File.ReadAllBytesAsync(srcFilePath);

            if (bytes.Length <= UploadChunkSize)
            {
                using var body = new MemoryStream(bytes, writable: false);
                await client.Files.UploadAsync(destFilePath, mode: WriteMode.Overwrite.Instance, body: body);
                return;
            }

            string sessionId = null;
            for (long offset = 0; offset < bytes.Length; offset += UploadChunkSize)
            {
                var length = (int)Math.Min(UploadChunkSize, bytes.Length - offset);
                using var chunk = new MemoryStream(bytes, (int)offset, length, writable: false);
                var isLast = offset + length >= bytes.Length;

                if (sessionId == null)
                {
                    sessionId = (await client.Files.UploadSessionStartAsync(body: chunk)).SessionId;
                }
                else
                {
                    var cursor = new UploadSessionCursor(sessionId, (ulong)offset);
                    if (isLast)
                        await client.Files.UploadSessionFinishAsync(cursor, new CommitInfo(destFilePath, mode: WriteMode.Overwrite.Instance), body: chunk);
                    else
                        await client.Files.UploadSessionAppendV2Async(cursor, body: chunk);
                }
            }
        }

        public async Task<bool> Download(DropboxSettings settings, string downloadToFolder, string[] filesToDownload)
        {
            using var dbxTeam = new DropboxTeamClient(settings.AccessToken, settings.RefreshToken, settings.AppKey, settings.AppSecret, new DropboxClientConfig());
            var team = dbxTeam.Team.MembersListAsync().Result;
            if (team.Members.Count > 0)
            {
                var cwsMember = team.Members.SingleOrDefault(z => z.Profile.Email == settings.UserEmail);
                if (cwsMember != null)
                {
                    var dbx = dbxTeam.AsMember(cwsMember.Profile.TeamMemberId);
                    var account = await dbx.Users.GetCurrentAccountAsync();
                    var nsId = new PathRoot.NamespaceId(account.RootInfo.RootNamespaceId);

                    foreach (var fileToDownload in filesToDownload)
                    {
                        var fileName = Path.GetFileName(fileToDownload);

                        try
                        {
                            await Download(dbx, nsId, fileToDownload, Path.Combine(downloadToFolder, fileName));
                        }
                        catch
                        {
                        }
                    }
                }
            }

            return true;
        }

        public async Task<byte[]> DownloadAsBytes(DropboxSettings settings, string fileToDownload)
        {
            using var dbxTeam = new DropboxTeamClient(settings.AccessToken, settings.RefreshToken, settings.AppKey, settings.AppSecret, new DropboxClientConfig());
            var team = await dbxTeam.Team.MembersListAsync();
            if (team.Members.Count == 0)
                return null;

            var cwsMember = team.Members.SingleOrDefault(z => z.Profile.Email == settings.UserEmail);
            if (cwsMember == null)
                return null;

            var dbx = dbxTeam.AsMember(cwsMember.Profile.TeamMemberId);
            var account = await dbx.Users.GetCurrentAccountAsync();
            var nsId = new PathRoot.NamespaceId(account.RootInfo.RootNamespaceId);

            try
            {
                using var response = await dbx.WithPathRoot(nsId).Files.DownloadAsync(fileToDownload);
                return await response.GetContentAsByteArrayAsync();
            }
            catch (ApiException<DownloadError> ex) when (ex.ErrorResponse.IsPath && ex.ErrorResponse.AsPath.Value.IsNotFound)
            {
                // File does not exist in Dropbox
                return null;
            }
        }

        public async Task<bool> CreateFolder(DropboxSettings settings, string newfolderNameIncludingPath)
        {
            using var dbxTeam = new DropboxTeamClient(settings.AccessToken, settings.RefreshToken, settings.AppKey, settings.AppSecret, new DropboxClientConfig());
            var team = dbxTeam.Team.MembersListAsync().Result;
            if (team.Members.Count > 0)
            {
                var cwsMember = team.Members.SingleOrDefault(z => z.Profile.Email == settings.UserEmail);
                if (cwsMember != null)
                {
                    var dbx = dbxTeam.AsMember(cwsMember.Profile.TeamMemberId);
                    var account = await dbx.Users.GetCurrentAccountAsync();
                    var nsId = new PathRoot.NamespaceId(account.RootInfo.RootNamespaceId);

                    if (await FolderExists(dbx, nsId, newfolderNameIncludingPath))
                    {
                        Console.WriteLine($"Folder '{newfolderNameIncludingPath}' already exists.");
                        return true;
                    }
                    else
                    {
                        return await CreateNewFolder(dbx, nsId, newfolderNameIncludingPath);
                    }
                }
            }
            return false;
        }

        private static async Task Download(DropboxClient client, PathRoot.NamespaceId nsId, string filePath, string localFilePath)
        {
            using var response = await client.WithPathRoot(nsId).Files.DownloadAsync(filePath);
            using var fileStream = File.Create(localFilePath);
            (await response.GetContentAsStreamAsync()).CopyTo(fileStream);
        }

        private static async Task<bool> CreateNewFolder(DropboxClient client, PathRoot.NamespaceId nsId, string newfolderNameIncludingPath)
        {
            try
            {
                var folderResult = await client.WithPathRoot(nsId).Files.CreateFolderV2Async(new CreateFolderArg(newfolderNameIncludingPath));
                Console.WriteLine($"Folder '{folderResult.Metadata.PathDisplay}' created successfully.");
                return true;
            }
            catch (ApiException<CreateFolderError> ex)
            {
                Console.WriteLine($"Error creating folder: {ex.ErrorResponse}");
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                return false;
            }
        }

        private static async Task<bool> FolderExists(DropboxClient dbx, PathRoot.NamespaceId nsId, string folderPath)
        {
            try
            {
                // Check if the folder exists
                var metadata = await dbx.WithPathRoot(nsId).Files.GetMetadataAsync(folderPath);
                return metadata.IsFolder;
            }
            catch (ApiException<GetMetadataError> ex)
            {
                // If error is not_found, it means the folder does not exist
                if (ex.ErrorResponse.IsPath && ex.ErrorResponse.AsPath.Value.IsNotFound)
                {
                    return false;
                }
                Console.WriteLine($"Error: {ex.Message}");
                throw;
            }
        }

    }
}
