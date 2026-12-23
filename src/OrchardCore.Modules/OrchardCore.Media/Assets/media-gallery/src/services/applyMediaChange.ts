import type { IFileLibraryItemDto } from "@bloom/media/interfaces";
import { useFileLibraryManager, type MediaChange } from "./FileLibraryManager";

/**
 * A media change broadcast by the server to the viewers of a folder.
 *
 * `item` is the added file, as `GetDirectoryContent` returns it. It is absent when the server could not resolve it.
 */
export interface IMediaChangedMessage {
  action?: string;
  path?: string;
  newPath?: string;
  item?: IFileLibraryItemDto;
}

/**
 * Translates a broadcast media event into a {@link MediaChange}, or null when the folder has to be loaded again.
 */
export function toMediaChange(message: IMediaChangedMessage): MediaChange | null {
  const action = message?.action;
  const path = message?.path;

  if (!action || !path) {
    return null;
  }

  switch (action) {
    case "fileUploaded":
    case "fileCopied":
      return message.item ? { kind: "fileAdded", item: message.item } : null;

    case "fileDeleted":
      return { kind: "fileRemoved", filePath: path };

    case "fileMoved":
      return message.item ? { kind: "fileMoved", oldPath: path, item: message.item } : null;

    case "directoryDeleted":
      return { kind: "directoryRemoved", directoryPath: path };

    default:
      // A new folder isn't added from the event, since the server doesn't check that each viewer of its parent folder can
      // access it.
      return null;
  }
}

/**
 * Applies a broadcast media change to the store. Returns `false` when the caller has to load the folder again instead.
 */
export function applyMediaChange(message: IMediaChangedMessage): boolean {
  const change = toMediaChange(message);

  if (change === null) {
    return false;
  }

  useFileLibraryManager().applyChange(change);

  return true;
}
