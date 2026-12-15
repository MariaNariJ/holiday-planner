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
    cancellationStatus: 'pending' | 'approved' | 'denied' | null
    cancellationReason: string | null
    fromTime: string | null // "10:00", only for part of a day
    toTime: string | null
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
    fromTime: string | null // "10:00", only for part of a day
    toTime: string | null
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
    weeklyHours: number // Actual weekly working hours
}

// One working day, times as "HH:mm". null = does not work that day.
export type WorkDay = { from: string; to: string } | null

// Monday to Friday, same as the work schedule API from #77/#82
export type WeekSchedule = {
    monday: WorkDay
    tuesday: WorkDay
    wednesday: WorkDay
    thursday: WorkDay
    friday: WorkDay
}

// What the system owner fills in to create an employee; the server makes the id.
// Weekly hours are not typed in; they come from the schedule.
export type NewEmployee = Omit<Employee, 'id' | 'weeklyHours'> & {
    schedule: WeekSchedule
    temporaryPassword: string
}

// One work schedule period from the API
export type WorkSchedulePeriod = WeekSchedule & {
    id: string
    validFrom: string
    validTo: string | null // empty for the latest
    isCurrent: boolean
}
// One period away in team calendar
export type TeamAbsence = {
    fromDate: string
    toDate: string
    status: 'approved' | 'pending'
}

// One employee and periods away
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

// One holiday account on a date
export type AccountBalance = {
    earned: number
    used: number
    pending: number
    available: number
    nextExpiry: string | null
}

// Both accounts on a date
export type Balance = {
    date: string
    weeks1To5: AccountBalance
    week6: AccountBalance
}

// A request to cancel approved holiday, as accounting sees it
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

// Remaining hours for one employee
export type EmployeeLiability = {
    userId: string
    fullName: string
    weeks1To5Hours: number
    week6Hours: number
}

// Remaining hours for the whole company on a date
export type Liability = {
    date: string
    employees: EmployeeLiability[]
    totalWeeks1To5Hours: number
    totalWeek6Hours: number
}

