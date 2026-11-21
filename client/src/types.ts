export type Account = 'weeks_1_5' | 'week_6'
export type RequestStatus = 'pending' | 'approved' | 'denied' | 'cancelled'

export type HolidayRequest = {
    id: string
    account: Account
    fromDate: string
    toDate: string
    hours: number
    status: RequestStatus
    comment: string | null // employee comment
    decisionComment: string | null // deny reason
}

// A holiday request as accounting sees it, with the employee's name.
export type Approval = {
    id: string
    employeeName: string
    account: Account
    fromDate: string
    toDate: string
    hours: number
    status: RequestStatus
    comment: string | null
    decidedAt: string | null // null while pending
    decisionComment: string | null // deny reason
}

// Roles in the system
export type Role = 'employee' | 'accounting' | 'system_owner'

// One employee as accounting sees them on the Employees page
export type Employee = {
    id: string
    fullName: string
    email: string
    role: Role
    employmentStart: string // "2024-01-01"
    weeklyHours: number // 37 = full-time
}
// What accounting fills in to create an employee; the server makes the id
export type NewEmployee = Omit<Employee, 'id'> & {
    temporaryPassword: string
}


