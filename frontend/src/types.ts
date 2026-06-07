export interface RoleSummary {
  roleKey: string;
  roleDisplayName: string;
}

export interface JobDescription {
  roleKey: string;
  roleDisplayName: string;
  description: string;
  requiredSkills: string[];
}

export interface SkillScore {
  skill: string;
  percentage: number;
}

export interface AnalyzeResult {
  roleKey: string;
  isMatched: boolean;
  matchPercentage: number;
  topSkills: SkillScore[];
  summary: string;
}

export interface ApiError {
  message: string;
  detail?: string | null;
}
