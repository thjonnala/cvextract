import { useEffect, useState } from 'react';
import './App.css';
import { analyzeResume, ApiRequestError, getJobDescription, getRoles } from './api';
import { validateFile } from './fileValidation';
import { RoleSelector } from './components/RoleSelector';
import { JobDescriptionPanel } from './components/JobDescriptionPanel';
import { FileUpload } from './components/FileUpload';
import { ResultsCard } from './components/ResultsCard';
import type { AnalyzeResult, JobDescription, RoleSummary } from './types';

export default function App() {
  const [roles, setRoles] = useState<RoleSummary[]>([]);
  const [rolesError, setRolesError] = useState<string | null>(null);

  const [selectedRoleKey, setSelectedRoleKey] = useState<string | null>(null);
  const [jobDescription, setJobDescription] = useState<JobDescription | null>(null);
  const [jdLoading, setJdLoading] = useState(false);

  const [file, setFile] = useState<File | null>(null);
  const [fileError, setFileError] = useState<string | null>(null);

  const [analyzing, setAnalyzing] = useState(false);
  const [analyzeError, setAnalyzeError] = useState<string | null>(null);
  const [result, setResult] = useState<AnalyzeResult | null>(null);

  // Load the role list once on mount.
  useEffect(() => {
    const controller = new AbortController();
    getRoles(controller.signal)
      .then(setRoles)
      .catch((err) => {
        if (err.name !== 'AbortError') {
          setRolesError('Could not load roles. Is the API running?');
        }
      });
    return () => controller.abort();
  }, []);

  // Load the job description whenever the role changes.
  useEffect(() => {
    if (!selectedRoleKey) {
      setJobDescription(null);
      return;
    }
    const controller = new AbortController();
    setJdLoading(true);
    setJobDescription(null);
    getJobDescription(selectedRoleKey, controller.signal)
      .then(setJobDescription)
      .catch((err) => {
        if (err.name !== 'AbortError') setJobDescription(null);
      })
      .finally(() => setJdLoading(false));
    return () => controller.abort();
  }, [selectedRoleKey]);

  const handleSelectRole = (roleKey: string) => {
    setSelectedRoleKey(roleKey);
    setResult(null);
    setAnalyzeError(null);
  };

  const handleFileSelected = (selected: File | null) => {
    setResult(null);
    setAnalyzeError(null);
    if (!selected) {
      setFile(null);
      setFileError(null);
      return;
    }
    const validation = validateFile(selected);
    if (!validation.valid) {
      setFile(null);
      setFileError(validation.error ?? 'Invalid file.');
      return;
    }
    setFile(selected);
    setFileError(null);
  };

  const handleAnalyze = async () => {
    if (!selectedRoleKey || !file) return;
    setAnalyzing(true);
    setAnalyzeError(null);
    setResult(null);
    try {
      const analysis = await analyzeResume(selectedRoleKey, file);
      setResult(analysis);
    } catch (err) {
      const message =
        err instanceof ApiRequestError ? err.message : 'Something went wrong while analyzing the CV.';
      setAnalyzeError(message);
    } finally {
      setAnalyzing(false);
    }
  };

  const canAnalyze = Boolean(selectedRoleKey) && Boolean(file) && !fileError && !analyzing;

  return (
    <div className="app">
      <header
        className="app__header"
        role="img"
        aria-label="AI Resume Screening — optimizing your business recruitment strategy"
      >
        <h1 className="visually-hidden">AI-powered resume matching for faster hiring</h1>
      </header>

      {rolesError && <div className="banner banner--error">{rolesError}</div>}

      <main className="app__grid">
        <section className="panel">
          <RoleSelector
            roles={roles}
            selectedRoleKey={selectedRoleKey}
            onSelect={handleSelectRole}
            disabled={analyzing}
          />

          <FileUpload
            selectedFile={file}
            error={fileError}
            disabled={analyzing}
            onFileSelected={handleFileSelected}
          />

          <button className="analyze-btn" onClick={handleAnalyze} disabled={!canAnalyze}>
            {analyzing ? 'Analyzing…' : 'Analyze'}
          </button>

          {analyzeError && (
            <div className="banner banner--error" role="alert">
              {analyzeError}
            </div>
          )}
        </section>

        <section className="panel">
          <JobDescriptionPanel jobDescription={jobDescription} loading={jdLoading} />
        </section>
      </main>

      {result && (
        <section className="app__results">
          <ResultsCard result={result} />
        </section>
      )}
    </div>
  );
}
