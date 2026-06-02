import axios from 'axios'
import type { Review } from '../types'

const api = axios.create({
  baseURL: '/api',
  headers: { 'Content-Type': 'application/json' },
})

export const reviewsApi = {
  list: (skip = 0, take = 50) =>
    api.get<Review[]>('/reviews', { params: { skip, take } }).then(r => r.data),

  getById: (id: string) =>
    api.get<Review>(`/reviews/${id}`).then(r => r.data),

  uploadDiff: (file: File) => {
    const form = new FormData()
    form.append('file', file)
    return api.post<{ reviewId: string }>('/reviews/upload', form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    }).then(r => r.data)
  },
}

export default api
