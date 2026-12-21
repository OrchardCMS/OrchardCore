using System;
using System.Collections.Generic;
using Microsoft.Extensions.Localization;
using OrchardCore.Localization;

namespace OrchardCore.Media.Services;

/// <summary>
/// Necessary because of IStringLocalizer of T
/// </summary>
public class MediaJSLocalizer(IStringLocalizer<MediaJSLocalizer> S, IStringLocalizerFactory localizerFactory) : IJSLocalizer
{
    /// <summary>
    /// This dictionary needs to be affected either here or
    /// in a .cshtml template for the po Extractor to find the strings to translate.
    /// </summary>
    /// <returns>Returns a list of localized strings</returns>
    public IDictionary<string, string> GetLocalizations(string group)
    {
        if (string.Equals(group, "media-gallery", StringComparison.OrdinalIgnoreCase))
        {
            return new Dictionary<string, string>
            {
                // App layout
                { "DropHere", S["Drop your file here"].Value },
                { "DropTitle", S["Your files will be uploaded to the current folder when you drop them here."].Value },
                { "UploadFiles", S["Upload files"].Value },
                { "DeleteAll", localizerFactory.Localize(CommonLocalizationSources.Delete).Value },
                { "DownloadAll", S["Download"].Value },
                { "Filter", S["Search and filter..."].Value },
                { "FileLibrary", S["Files"].Value },
                { "FolderEmpty", S["This folder is empty"].Value },
                { "FolderFilterEmpty", S["Nothing to show with this filter"].Value },
                // File items table
                { "SelectAll", S["Select all"].Value },
                { "SelectNone", S["Select none"].Value },
                { "NameHeader", localizerFactory.Localize(CommonLocalizationSources.Name).Value },
                { "LastModifyHeader", S["Last modified"].Value },
                { "SizeHeader", S["Size"].Value },
                // File context menu
                { "Rename", S["Rename"].Value },
                { "RenameSingleFileTitle", S["Rename file"].Value },
                { "Move", S["Move"].Value },
                { "MoveSingleFileTitle", S["Move file"].Value },
                { "Copy", S["Copy"].Value },
                { "CopySingleFileTitle", S["Copy file"].Value },
                { "View", S["View"].Value },
                { "Download", S["Download"].Value },
                { "Delete", localizerFactory.Localize(CommonLocalizationSources.Delete).Value },
                { "DeleteFileTitle", S["Delete file"].Value },
                { "DeleteSingleFileMessage", S["Are you sure you want to delete this file?"].Value },
                { "DeleteMultipleFilesMessage", S["Are you sure you want to delete these files?"].Value },
                // File action modal
                { "Filename", S["File name"].Value },
                { "SelectFolder", S["Select a folder"].Value },
                { "SelectFile", S["Select a file"].Value },
                // Move confirmation modal
                { "MoveFileTitle", S["Move file(s)"].Value },
                { "MoveFileMessage", S["Are you sure you want to move the selected file(s) to this folder?"].Value },
                { "SameFolderMessage", S["The file is already in this folder"].Value },
                // Folder action modal
                { "ActionFolderTitle", S["Folder action"].Value },
                { "ActionFolderMessage", S["What do you want to do with this folder?"].Value },
                { "CreateSubFolder", S["Create a subfolder"].Value },
                { "CreateFolderTitle", S["Create folder"].Value },
                { "DeleteFolderTitle", S["Delete folder"].Value },
                { "DeleteFolderMessage", S["Are you sure you want to delete this folder?"].Value },
                // Common modal buttons
                { "Ok", localizerFactory.Localize(CommonLocalizationSources.Ok).Value },
                { "Cancel", localizerFactory.Localize(CommonLocalizationSources.Cancel).Value },
                // Upload component
                { "SizeError", S["Error:"].Value },
                { "Uploads", S["Uploads"].Value },
                { "Errors", S["Errors"].Value },
                { "ClearErrors", S["Clear errors"].Value },
                { "UploadResumed", S["Resumed"].Value },
                { "PauseUpload", S["Pause upload"].Value },
                { "ResumeUpload", S["Resume upload"].Value },
                { "CopyError", S["Copy error"].Value },
                { "Copied", S["Copied!"].Value },
                // Pager component
                { "PagerFirstButton", S["First"].Value },
                { "PagerPreviousButton", S["Previous"].Value },
                { "PagerNextButton", S["Next"].Value },
                { "PagerLastButton", S["Last"].Value },
                // Error messages
                { "Error", S["This file exceeds the maximum upload size."].Value },
                { "ErrorMovingFile", S["Error moving file"].Value },
                { "ErrorGetFolders", S["Error getting folders"].Value },
                { "ErrorDeleteRootFolder", S["Cannot delete the root folder."].Value },
                { "FailedDownload", S["Failed to download file"].Value },
                // Authorization messages
                { "MediaAuthFailed", S["Could not sign in to the Media API. The sign-in service at {0} could not be reached — check that OpenID Connect is enabled and the Media API bearer client is configured, or switch the Media API to Cookie authentication in the Media settings."].Value },
                { "Unauthorized", S["Unauthorized"].Value },
                { "UnauthorizedFile", S["You are not authorized to perform this action on this file."].Value },
                { "UnauthorizedFiles", S["You are not authorized to perform this action on these files."].Value },
                { "UnauthorizedFolder", S["You are not authorized to perform this action on this folder."].Value },
                // Success messages
                { "Success", S["Success"].Value },
                { "FilesMoved", S["File(s) moved successfully."].Value },
                { "FileCopied", S["File copied successfully."].Value },
                // Validation messages
                { "ValidationError", S["Validation error"].Value },
                { "ValidationErrorUploadFileExist", S["A file with this name already exists in the current folder."].Value },
                { "ValidationFileExtensionRequired", S["Invalid file extension"].Value },
                { "ValidationFilenameRequired", S["File name is required."].Value },
                { "ValidationFolderRequired", S["A folder must be selected."].Value },
                // Storage info popover
                { "StorageInfo", S["Storage info"].Value },
                { "AvailableStorage", S["Available storage"].Value },
                // Images pasted in the HTML editors
                { "PasteUploading", S["Uploading the pasted image..."].Value },
                { "PasteUploaded", S["The pasted image was uploaded to the media library."].Value },
                { "PasteUploadFailed", S["The pasted image could not be uploaded: {0}"].Value },
                { "PasteNotInserted", S["The pasted image was uploaded to {0} but could not be inserted."].Value },
                { "PasteIgnored", S["Pasted images are ignored in this editor."].Value },
                { "PasteUnsupportedType", S["This type of image can't be pasted: {0}"].Value },
                { "PasteTooLarge", S["The pasted image exceeds the maximum upload size of {0}."].Value },
                { "PasteUnavailable", S["The media library is not available, so the pasted image can't be uploaded."].Value },
                { "PasteInProgress", S["Wait for the pasted images to be uploaded before saving."].Value },
                { "PasteLocalRemoved", S["The pasted images linking to files of this device were removed, as the site can't show them."].Value },
            };
        }

        if (string.Equals(group, "media-field", StringComparison.OrdinalIgnoreCase))
        {
            return new Dictionary<string, string>
            {
                { "noImages", S["No files"].Value },
                { "addMedia", S["Add media"].Value },
                { "removeMedia", localizerFactory.Localize(CommonLocalizationSources.Remove).Value },
                { "downloadMedia", S["Download"].Value },
                { "mediaText", S["Media text"].Value },
                { "editMediaText", S["Enter media text"].Value },
                { "anchor", S["Anchor"].Value },
                { "editAnchor", S["Select an anchor"].Value },
                { "resetAnchor", S["Reset anchor"].Value },
                { "ok", S["OK"].Value },
                { "cancel", localizerFactory.Localize(CommonLocalizationSources.Cancel).Value },
                { "mediaNotFound", S["Not found"].Value },
                { "mediaTemporarilyUnavailable", S["Temporarily unavailable"].Value },
                { "smallThumbsTitle", S["Small thumbs"].Value },
                { "largeThumbsTitle", S["Large thumbs"].Value },
                { "dropFiles", S["Drop files here"].Value },
                { "uploads", S["Uploads"].Value },
                { "errors", S["Errors"].Value },
                { "clearErrors", S["Clear errors"].Value },
                { "fileTooLarge", S["This file exceeds the maximum upload size of {0}."].Value },
                { "selectMedia", S["Select media"].Value },
                { "loadingMediaBrowser", S["Loading media browser..."].Value },
            };
        }

        return null;
    }
}
