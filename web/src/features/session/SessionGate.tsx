import { useCallback, useEffect, useState, type FormEvent } from 'react'
import App from '../../App'
import './session.css'

export type SessionUser = { userId: string; roles: string[] }

export function SessionGate() {
  const [user, setUser] = useState<SessionUser | null>(null)
  const [checking, setChecking] = useState(true)
  const [userId, setUserId] = useState('')
  const [password, setPassword] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const expireSession = useCallback(() => setUser(null), [])

  useEffect(() => {
    const request = new AbortController()
    void (async () => {
      try {
        const response = await fetch('/api/session', { signal: request.signal })
        if (response.ok) setUser(await response.json() as SessionUser)
        else if (response.status !== 401) setError('Could not check your session.')
      } catch {
        if (!request.signal.aborted) setError('Could not connect to the API.')
      } finally {
        if (!request.signal.aborted) setChecking(false)
      }
    })()
    return () => request.abort()
  }, [])

  async function login(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    setBusy(true)
    setError('')
    try {
      const response = await fetch('/api/session/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Warehouse-Request': '1' },
        body: JSON.stringify({ userId, password }),
      })
      if (response.status === 401) throw new Error('Incorrect user ID or password.')
      if (response.status === 429) throw new Error('Too many attempts. Try again in a minute.')
      if (!response.ok) throw new Error('Could not sign in.')
      setUser(await response.json() as SessionUser)
      setPassword('')
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not sign in.')
    } finally {
      setBusy(false)
    }
  }

  async function logout() {
    if (busy) return
    setBusy(true)
    setError('')
    try {
      const response = await fetch('/api/session/logout', {
        method: 'POST',
        headers: { 'X-Warehouse-Request': '1' },
      })
      if (!response.ok && response.status !== 401) throw new Error('Could not sign out.')
      setUser(null)
    } catch {
      setError('Could not sign out. Please try again.')
    } finally {
      setBusy(false)
    }
  }

  if (checking) return <main className="session-page" role="status">Checking session…</main>
  if (user) {
    return <App user={user} onLogout={() => void logout()} onSessionExpired={expireSession} logoutBusy={busy} sessionError={error} />
  }

  return (
    <main className="session-page">
      <form className="session-form" onSubmit={(event) => void login(event)}>
        <p className="window-eyebrow">Digital Twin Warehouse</p>
        <h1>Sign in</h1>
        <label>
          User ID
          <input autoComplete="username" maxLength={64} required value={userId} onChange={(event) => setUserId(event.target.value)} />
        </label>
        <label>
          Password
          <input type="password" autoComplete="current-password" maxLength={256} required value={password} onChange={(event) => setPassword(event.target.value)} />
        </label>
        {error && <p role="alert">{error}</p>}
        <button type="submit" disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</button>
      </form>
    </main>
  )
}

