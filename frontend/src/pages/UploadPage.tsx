import { useState, useCallback } from 'react'
import { useDropzone } from 'react-dropzone'
import { useNavigate } from 'react-router-dom'
import { reviewsApi } from '../api/client'
import { UploadCloud } from 'lucide-react'

export default function UploadPage() {
  const navigate = useNavigate()
  const [file, setFile] = useState<File | null>(null)
  const [pasteContent, setPasteContent] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [uploading, setUploading] = useState(false)

  const onDrop = useCallback((accepted: File[]) => {
    const f = accepted[0]
    if (!f) return
    const ext = f.name.toLowerCase()
    if (!ext.endsWith('.diff') && !ext.endsWith('.patch')) {
      setError('Only .diff and .patch files are accepted.')
      return
    }
    setFile(f)
    setError(null)
  }, [])

  const { getRootProps, getInputProps, isDragActive } = useDropzone({
    onDrop,
    accept: { 'text/plain': ['.diff', '.patch'] },
    multiple: false,
  })

  const handleSubmit = async () => {
    if (!file && !pasteContent.trim()) {
      setError('Please provide a diff file or paste diff content.')
      return
    }

    setUploading(true)
    setError(null)

    try {
      let uploadFile = file
      if (!uploadFile && pasteContent.trim()) {
        const blob = new Blob([pasteContent], { type: 'text/plain' })
        uploadFile = new File([blob], 'manual.diff', { type: 'text/plain' })
      }

      const result = await reviewsApi.uploadDiff(uploadFile!)
      navigate(`/reviews/${result.reviewId ?? result}`)
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Upload failed.')
    } finally {
      setUploading(false)
    }
  }

  return (
    <div className="max-w-2xl mx-auto space-y-6">
      <h1 className="text-2xl font-bold">Upload Diff for Review</h1>

      <div
        {...getRootProps()}
        className={`
          border-2 border-dashed rounded-lg p-10 text-center cursor-pointer transition-colors
          ${isDragActive ? 'border-primary bg-primary/5' : 'border-border hover:border-primary/50'}
        `}
      >
        <input {...getInputProps()} />
        <UploadCloud className="mx-auto mb-3 text-muted-foreground" size={40} />
        {file ? (
          <div>
            <p className="font-medium">{file.name}</p>
            <p className="text-xs text-muted-foreground mt-1">{(file.size / 1024).toFixed(1)} KB</p>
          </div>
        ) : isDragActive ? (
          <p className="text-primary">Drop the diff here…</p>
        ) : (
          <div>
            <p className="font-medium">Drop a .diff or .patch file here</p>
            <p className="text-sm text-muted-foreground mt-1">or click to browse</p>
          </div>
        )}
      </div>

      <div className="text-center text-muted-foreground text-sm">— or paste diff content —</div>

      <textarea
        value={pasteContent}
        onChange={e => { setPasteContent(e.target.value); setFile(null) }}
        placeholder="Paste unified diff here..."
        rows={12}
        className="w-full rounded-lg border bg-background px-3 py-2 text-sm font-mono placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring resize-y"
      />

      {error && <p className="text-sm text-destructive">{error}</p>}

      <button
        onClick={handleSubmit}
        disabled={uploading || (!file && !pasteContent.trim())}
        className="w-full py-2.5 bg-primary text-primary-foreground rounded-md font-medium hover:bg-primary/90 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
      >
        {uploading ? 'Submitting…' : 'Submit for Review'}
      </button>
    </div>
  )
}
