import styles from '../styles/BalanceCard.module.css'

type Props = {
    title: string
    tag: string
    hours: number | null
    note: string
    expiry?: string
    variant: 'weeks15' | 'week6'
}

export default function BalanceCard({ title, tag, hours, note, expiry, variant }: Props) {
    return (
        <section className={`${styles.card} ${styles[variant]}`}>
            <div className={styles.header}>
                <h2 className={styles.title}>{title}</h2>
                <span className={styles.tag}>{tag}</span>
            </div>
            <span className={styles.hours}>{hours === null ? '–' : `${hours.toFixed(2)} h`}</span>
            <span className={styles.note}>{note}</span>
            {expiry && <span className={styles.note}>{expiry}</span>}
        </section>
    )
}