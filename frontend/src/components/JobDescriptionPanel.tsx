import type { JobDescription } from '../types';

interface Props {
  jobDescription: JobDescription | null;
  loading: boolean;
}

/** Read-only panel showing the selected role's job description and required skills. */
export function JobDescriptionPanel({ jobDescription, loading }: Props) {
  if (loading) {
    return <div className="jd-panel jd-panel--muted">Loading job description…</div>;
  }

  if (!jobDescription) {
    return <div className="jd-panel jd-panel--muted">Select a role to see its job description.</div>;
  }

  return (
    <div className="jd-panel" aria-live="polite">
      <h3>{jobDescription.roleDisplayName}</h3>
      <p>{jobDescription.description}</p>
      {jobDescription.requiredSkills.length > 0 && (
        <>
          <h4>Required skills</h4>
          <ul className="skill-chips">
            {jobDescription.requiredSkills.map((skill) => (
              <li key={skill} className="skill-chip">
                {skill}
              </li>
            ))}
          </ul>
        </>
      )}
    </div>
  );
}
