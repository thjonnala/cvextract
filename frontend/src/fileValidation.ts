export const MAX_FILE_BYTES = 10 * 1024 * 1024; // 10 MB — keep in sync with the backend.

const ALLOWED_EXTENSIONS = ['.pdf', '.docx'];
const ALLOWED_MIME_TYPES = [
  'application/pdf',
  'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
  'application/octet-stream', // some browsers report a generic type
  '',
];

export interface FileValidationResult {
  valid: boolean;
  error?: string;
}

/** Mirrors the server-side rules so users get immediate feedback. */
export function validateFile(file: File): FileValidationResult {
  const name = file.name.toLowerCase();
  const hasAllowedExtension = ALLOWED_EXTENSIONS.some((ext) => name.endsWith(ext));
  if (!hasAllowedExtension) {
    return { valid: false, error: 'Only .pdf and .docx files are accepted.' };
  }

  if (!ALLOWED_MIME_TYPES.includes(file.type)) {
    return { valid: false, error: `Unexpected file type "${file.type}". Please upload a PDF or DOCX.` };
  }

  if (file.size <= 0) {
    return { valid: false, error: 'The selected file is empty.' };
  }

  if (file.size > MAX_FILE_BYTES) {
    return { valid: false, error: 'File exceeds the maximum size of 10 MB.' };
  }

  return { valid: true };
}
