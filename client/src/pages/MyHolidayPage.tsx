import BalanceCard from '../components/BalanceCard'
import styles from '../styles/MyHolidayPage.module.css'

// Sample data until the API is ready
const balance = {
    weeks15Hours: 38.3,
    week6Hours: 14.5,
}

export default function MyHolidayPage() {
    return (
        <>
            <div className={styles.header}>
                <h1>My holiday</h1>
                <button type="button" className={styles.newButton}>+ New request</button>
            </div>

            <div className={styles.cards}>
                <BalanceCard
                    variant="weeks15"
                    title="Holiday · weeks 1–5"
                    tag="Holiday Act"
                    hours={balance.weeks15Hours}
                    note="Available now · earning 15.42 h (2.08 days) a month"
                />
                <BalanceCard
                    variant="week6"
                    title="6th holiday week"
                    tag="KL agreement"
                    hours={balance.week6Hours}
                    note="Free to book until 30 Apr 2027"
                />
            </div>
        </>
    )
}