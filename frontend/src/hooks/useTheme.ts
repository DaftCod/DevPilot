type Theme = 'light' | 'dark' | 'system'

const getInitialTheme = (): Theme => {
  try {
    return (localStorage.getItem('devpilot-theme') as Theme) ?? 'system'
  } catch {
    return 'system'
  }
}

export function useThemeStore() {
  const theme = getInitialTheme()
  const setTheme = (t: Theme) => {
    localStorage.setItem('devpilot-theme', t)
    window.location.reload()
  }
  return { theme, setTheme }
}
