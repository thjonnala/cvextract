import type { RoleSummary } from '../types';

interface Props {
  roles: RoleSummary[];
  selectedRoleKey: string | null;
  onSelect: (roleKey: string) => void;
  disabled?: boolean;
}

/** Accessible radio group for picking the target role. */
export function RoleSelector({ roles, selectedRoleKey, onSelect, disabled }: Props) {
  return (
    <fieldset className="role-selector" disabled={disabled}>
      <legend>1. Choose a role</legend>
      <div className="role-options" role="radiogroup" aria-label="Target role">
        {roles.map((role) => (
          <label key={role.roleKey} className="role-option">
            <input
              type="radio"
              name="role"
              value={role.roleKey}
              checked={selectedRoleKey === role.roleKey}
              onChange={() => onSelect(role.roleKey)}
            />
            <span>{role.roleDisplayName}</span>
          </label>
        ))}
      </div>
    </fieldset>
  );
}
