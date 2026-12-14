import { useId } from "react";
import { themeChoices, themeLabels, useTheme, type ThemeChoice } from "../lib/theme";

export function ThemeSwitch({ className }: { className?: string }) {
  const [theme, setTheme] = useTheme();
  const id = useId();
  return (
    <div className={`theme-switch ${className ?? ""}`}>
      <label htmlFor={id}>Тема</label>
      <select id={id} value={theme} onChange={(e) => setTheme(themeChoices.find((c) => c === e.target.value) ?? "system")}>
        {themeChoices.map((choice: ThemeChoice) => (
          <option key={choice} value={choice}>{themeLabels[choice]}</option>
        ))}
      </select>
    </div>
  );
}
