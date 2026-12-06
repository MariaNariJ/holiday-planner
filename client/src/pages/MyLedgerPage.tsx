import { Link } from 'react-router-dom'
import LedgerTable from '../components/LedgerTable'

export default function MyLedgerPage() {
    return (
        <>
            <Link to="/my-holiday">← My holiday</Link>
            <h1>Holiday ledger</h1>
            <p>Month by month: how much holiday you earned, used and have left.</p>
            <LedgerTable />
        </>
    )
}