import type { NewEmployee, WeekSchedule, WorkDay } from '../types'

// One message per field that is wrong; an empty object means the form is valid
export type EmployeeErrors = Partial<Record<keyof NewEmployee, string>>

// Simple check: something@something.something, no spaces
const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

// "08:00": two digits, colon, two digits
const timePattern = /^\d{2}:\d{2}$/

export const minPasswordLength = 12

// The days in the form, in order, with the text shown to the user
export const weekdays: (keyof WeekSchedule)[] = ['monday', 'tuesday', 'wednesday', 'thursday', 'friday']
export const weekdayLabels: Record<keyof WeekSchedule, string> = {
    monday: 'Monday',
    tuesday: 'Tuesday',
    wednesday: 'Wednesday',
    thursday: 'Thursday',
    friday: 'Friday',
}

// Business Esbjerg's normal week: Mon–Thu 7.5 h, Fri 7 h = 37 h
export const defaultSchedule: WeekSchedule = {
    monday: { from: '08:00', to: '15:30' },
    tuesday: { from: '08:00', to: '15:30' },
    wednesday: { from: '08:00', to: '15:30' },
    thursday: { from: '08:00', to: '15:30' },
    friday: { from: '08:00', to: '15:00' },
}

// "08:30" -> 510 minutes after midnight
function toMinutes(time: string): number {
    const [hours, minutes] = time.split(':').map(Number)
    return hours * 60 + minutes
}

// A day is valid when both times are filled in and the end is after the start
function isValidDay(day: NonNullable<WorkDay>): boolean {
    return timePattern.test(day.from) && timePattern.test(day.to) && day.to > day.from
}

// Hours worked on one day; 0 for a day off or a day that isn't filled in correctly yet
export function dayHours(day: WorkDay): number {
    if (day === null || !isValidDay(day)) return 0
    return (toMinutes(day.to) - toMinutes(day.from)) / 60
}

export function weeklyHours(schedule: WeekSchedule): number {
    return weekdays.reduce((sum, day) => sum + dayHours(schedule[day]), 0)
}

// Message for a wrong schedule; undefined when it's fine
export function validateSchedule(schedule: WeekSchedule): string | undefined {
    const workingDays = weekdays.filter((day) => schedule[day] !== null)
    const badDay = workingDays.find((day) => !isValidDay(schedule[day]!))
    if (workingDays.length === 0) return 'Choose at least one working day.'
    if (badDay) return `${weekdayLabels[badDay]}: fill in both times, and the end must be after the start.`
    return undefined
}

export function validateEmployee(input: NewEmployee): EmployeeErrors {
    const errors: EmployeeErrors = {}

    if (input.fullName.trim() === '') {
        errors.fullName = 'Enter a name.'
    }
    const email = input.email.trim().toLowerCase()

    if (!emailPattern.test(email) || !email.endsWith('@businessesbjerg.com')) {
        errors.email = 'Enter a valid @businessesbjerg.com email.'
    }
    if (input.employmentStart === '') {
        errors.employmentStart = 'Choose a start date.'
    }

    const scheduleError = validateSchedule(input.schedule)
    if (scheduleError) errors.schedule = scheduleError

    if (input.temporaryPassword.length < minPasswordLength) {
        errors.temporaryPassword = `Use at least ${minPasswordLength} characters.`
    }

    return errors
}