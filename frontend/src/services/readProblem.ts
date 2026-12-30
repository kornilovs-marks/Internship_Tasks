interface ProblemDetails {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

export async function readProblem(response: Response, fallback: string): Promise<string> {
  try {
    const problem = (await response.json()) as ProblemDetails
    const messages = Object.values(problem.errors ?? {}).flat()

    if (messages.length > 0)
      return messages.join(' ')

    return problem.detail ?? problem.title ?? fallback
  } catch {
    return fallback
  }
}
