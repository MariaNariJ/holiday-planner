import type { RequestStatus } from '../types'
import styles from '../styles/StatusBadge.module.css'

const labels: Record<RequestStatus, string> = {
    pending: 'Pending',
    approved: 'Approved',
    denied: 'Denied',
    cancelled: 'Cancelled',
}

export default function StatusBadge({ status }: { status: RequestStatus }) {
    return <span className={`${styles.badge} ${styles[status]}`}>{labels[status]}</span>
}