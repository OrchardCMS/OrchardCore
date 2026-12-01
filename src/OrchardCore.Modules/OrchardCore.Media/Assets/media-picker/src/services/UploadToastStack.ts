// The container of the upload toasts of the page. Each attached media field shows its own toast; they are stacked in
// this container, fixed at the bottom right of the window and above the admin action bar, so that one never hides the
// progress or the errors of another. Their heights change as uploads are listed and dismissed, which the flex layout of
// the container follows.

export const UploadToastStackClass = "mf-upload-toast-stack";

/** Returns the container of the upload toasts, created the first time. */
export function getUploadToastStack(): HTMLElement {
  let stack = document.body.querySelector<HTMLElement>(`:scope > .${UploadToastStackClass}`);

  if (!stack) {
    stack = document.createElement("div");
    stack.className = UploadToastStackClass;
    document.body.appendChild(stack);
  }

  return stack;
}
