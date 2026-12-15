export type Account = 'weeks_1_5' | 'week_6'
export type RequestStatus = 'pending' | 'approved' | 'denied' | 'cancelled'

export type HolidayRequest = {
    id: string
    account: Account
    fromDate: string
    toDate: string
    hours: number
    status: RequestStatus
    comment: string | null
    decisionComment: string | null // deny reason
    cancellationStatus: 'pending' | 'approved' | 'denied' | null
    cancellationReason: string | null
    fromTime: string | null // "10:00", only for part of a day
    toTime: string | null
}

// A holiday request with the employee's name, for accounting
export type Approval = {
    id: string
    employeeName: string
    account: Account
    fromDate: string
    toDate: string
    hours: number
    status: RequestStatus
    comment: string | null
    decidedAt: string | null
    decisionComment: string | null
    fromTime: string | null
    toTime: string | null
}

export type Role = 'employee' | 'accounting' | 'system_owner'

export type Employee = {
    id: string
    fullName: string
    email: string
    role: Role
    employmentStart: string
    weeklyHours: number
}

// One working day, times as "HH:mm". null = does not work that day.
export type WorkDay = { from: string; to: string } | null

export type WeekSchedule = {
    monday: WorkDay
    tuesday: WorkDay
    wednesday: WorkDay
    thursday: WorkDay
    friday: WorkDay
}

// A new employee: the server makes the id, and weekly hours come from the schedule
export type NewEmployee = Omit<Employee, 'id' | 'weeklyHours'> & {
    schedule: WeekSchedule
    temporaryPassword: string
}

export type WorkSchedulePeriod = WeekSchedule & {
    id: string
    validFrom: string
    validTo: string | null // empty for the latest
    isCurrent: boolean
}

export type TeamAbsence = {
    fromDate: string
    toDate: string
    status: 'approved' | 'pending'
}

export type TeamMember = {
    id: string
    fullName: string
    absences: TeamAbsence[]
}

// One public holiday or company day off
export type DayOff = {
    date: string
    name: string
}

export type AccountBalance = {
    earned: number
    used: number
    pending: number
    available: number
    nextExpiry: string | null
}

export type Balance = {
    date: string
    weeks1To5: AccountBalance
    week6: AccountBalance
}

export type CancellationRequest = {
    id: string
    holidayRequestId: string
    employeeName: string
    account: Account
    fromDate: string
    toDate: string
    hours: number
    status: 'pending' | 'approved' | 'denied'
    createdAt: string
    decidedAt: string | null
    decisionComment: string | null
}

export type EmployeeLiability = {
    userId: string
    fullName: string
    weeks1To5Hours: number
    week6Hours: number
}

export type Liability = {
    date: string
    employees: EmployeeLiability[]
    totalWeeks1To5Hours: number
    totalWeek6Hours: number
}