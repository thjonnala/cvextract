import type { AnalyzeResult } from '../types';

interface Props {
  result: AnalyzeResult;
}

/** Displays the match verdict, score, top skills, and summary. */
export function ResultsCard({ result }: Props) {
  return (
    <div className="results-card" aria-live="polite">
      <div className="results-card__header">
        <h2>Result</h2>
        <span className={`badge ${result.isMatched ? 'badge--matched' : 'badge--not-matched'}`}>
          {result.isMatched ? 'Matched' : 'Not Matched'}
        </span>
      </div>

      <div className="match-score">
        <div className="match-score__labels">
          <span>Match percentage</span>
          <span className="match-score__value">{result.matchPercentage}%</span>
        </div>
        <div
          className="progress"
          role="progressbar"
          aria-valuenow={result.matchPercentage}
          aria-valuemin={0}
          aria-valuemax={100}
        >
          <div
            className={`progress__fill ${result.isMatched ? 'progress__fill--matched' : 'progress__fill--low'}`}
            style={{ width: `${result.matchPercentage}%` }}
          />
        </div>
      </div>

      <h3>Top skills</h3>
      <ul className="skill-bars">
        {result.topSkills.map((skill, index) => (
          <li key={`${skill.skill}-${index}`} className="skill-bar">
            <div className="skill-bar__labels">
              <span>{skill.skill}</span>
              <span>{skill.percentage}%</span>
            </div>
            <div className="progress progress--thin">
              <div className="progress__fill progress__fill--skill" style={{ width: `${skill.percentage}%` }} />
            </div>
          </li>
        ))}
      </ul>

      <h3>Summary</h3>
      <p className="results-summary">{result.summary}</p>
    </div>
  );
}
