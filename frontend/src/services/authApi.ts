import { readProblem } from './readProblem.ts'

export interface CurrentUser {
  email: string
}

const jsonHeaders = { 'Content-Type': 'application/json' }

// POST /api/auth/register: Identity uses the email address as the user name
export async function register(email: string, password: string): Promise<void> {
  const response = await fetch('/api/auth/register', {
    method: 'POST',
    headers: jsonHeaders,
    body: JSON.stringify({ email, password }),
  })

  if (!response.ok)
    throw new Error(await readProblem(response, 'Creating the account failed.'))
}

// POST /api/auth/login?useCookies=true: signs in and stores the authentication cookie
export async function login(email: string, password: string): Promise<void> {
  const response = await fetch('/api/auth/login?useCookies=true', {
    method: 'POST',
    headers: jsonHeaders,
    body: JSON.stringify({ email, password }),
  })

  if (response.status === 401)
    throw new Error('Wrong email or password.')

  if (!response.ok)
    throw new Error(await readProblem(response, 'Logging in failed.'))
}

// POST /api/auth/logout: removes the authentication cookie
export async function logout(): Promise<void> {
  const response = await fetch('/api/auth/logout', { method: 'POST' })

  if (!response.ok && response.status !== 401)
    throw new Error('Logging out failed.')
}

// GET /api/auth/manage/info: the signed-in user or null if nobody is signed in
export async function getCurrentUser(): Promise<CurrentUser | null> {
  const response = await fetch('/api/auth/manage/info')

  if (response.status === 401)
    return null

  if (!response.ok)
    throw new Error(`Checking the signed-in user failed with HTTP ${response.status}`)

  return (await response.json()) as CurrentUser
}
