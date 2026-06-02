import { Link } from 'react-router-dom'
import { useThemeStore } from '../hooks/useTheme'
import { Moon, Sun, Upload, List } from 'lucide-react'

export default function Navbar() {
  const { theme, setTheme } = useThemeStore()

  return (
    <nav className="border-b bg-card px-4 py-3 flex items-center justify-between">
      <Link to="/" className="text-xl font-bold text-primary">DevPilot</Link>
      <div className="flex items-center gap-4">
        <Link to="/" className="flex items-center gap-1 text-sm hover:text-primary transition-colors">
          <List size={16} /> Reviews
        </Link>
        <Link to="/upload" className="flex items-center gap-1 text-sm hover:text-primary transition-colors">
          <Upload size={16} /> Upload
        </Link>
        <button
          onClick={() => setTheme(theme === 'dark' ? 'light' : 'dark')}
          className="p-2 rounded-md hover:bg-accent transition-colors"
          aria-label="Toggle theme"
        >
          {theme === 'dark' ? <Sun size={16} /> : <Moon size={16} />}
        </button>
      </div>
    </nav>
  )
}
