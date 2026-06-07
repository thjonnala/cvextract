import { useRef } from 'react';

interface Props {
  selectedFile: File | null;
  error: string | null;
  disabled?: boolean;
  onFileSelected: (file: File | null) => void;
}

/** File input restricted to .pdf/.docx with inline validation messaging. */
export function FileUpload({ selectedFile, error, disabled, onFileSelected }: Props) {
  const inputRef = useRef<HTMLInputElement>(null);

  return (
    <div className="file-upload">
      <label htmlFor="cv-file">2. Upload a CV (.pdf or .docx, max 10 MB)</label>
      <div className="file-upload__row">
        <input
          ref={inputRef}
          id="cv-file"
          type="file"
          accept=".pdf,.docx,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document"
          disabled={disabled}
          onChange={(e) => onFileSelected(e.target.files?.[0] ?? null)}
          aria-describedby={error ? 'cv-file-error' : undefined}
          aria-invalid={error ? true : undefined}
        />
        {selectedFile && !error && (
          <span className="file-upload__name">
            {selectedFile.name} ({(selectedFile.size / 1024).toFixed(0)} KB)
          </span>
        )}
      </div>
      {error && (
        <p id="cv-file-error" className="field-error" role="alert">
          {error}
        </p>
      )}
    </div>
  );
}
