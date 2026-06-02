import { useEffect, useRef } from 'react'
import * as signalR from '@microsoft/signalr'
import { useQueryClient } from '@tanstack/react-query'

export function useSignalR() {
  const queryClient = useQueryClient()
  const connectionRef = useRef<signalR.HubConnection | null>(null)

  useEffect(() => {
    const connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/reviews')
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build()

    connection.on('ReviewCompleted', (data: { reviewId: string }) => {
      queryClient.invalidateQueries({ queryKey: ['reviews', data.reviewId] })
      queryClient.invalidateQueries({ queryKey: ['reviews'] })
    })

    connection.on('ReviewListUpdated', () => {
      queryClient.invalidateQueries({ queryKey: ['reviews'] })
    })

    connection.start().catch(console.error)
    connectionRef.current = connection

    return () => {
      connection.stop()
    }
  }, [queryClient])

  const joinReview = (reviewId: string) => {
    connectionRef.current?.invoke('JoinReviewGroup', reviewId).catch(console.error)
  }

  const leaveReview = (reviewId: string) => {
    connectionRef.current?.invoke('LeaveReviewGroup', reviewId).catch(console.error)
  }

  return { joinReview, leaveReview }
}
