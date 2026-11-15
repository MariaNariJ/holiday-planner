import type { NewEmployee } from '../types'

// One message per field that is wrong; an empty object means the form is valid
export type EmployeeErrors = Partial<Record<keyof NewEmployee, string>>

// Simple check: something@something.something, no spaces
const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export const minPasswordLength = 12

export function validateEmployee(input: NewEmployee): EmployeeErrors {
    const errors: EmployeeErrors = {}

    if (input.fullName.trim() === '') {
        errors.fullName = 'Enter a name.'
    }
    if (!emailPattern.test(input.email.trim())) {
        errors.email = 'Enter a valid email, like name@company.dk.'
    }
    if (input.employmentStart === '') {
        errors.employmentStart = 'Choose a start date.'
    }
    // Written this way so NaN (an empty number field) also fails
    if (!(input.weeklyHours > 0 && input.weeklyHours <= 37)) {
        errors.weeklyHours = 'Weekly hours must be more than 0 and at most 37.'
    }
    if (input.temporaryPassword.length < minPasswordLength) {
        errors.temporaryPassword = `Use at least ${minPasswordLength} characters.`
    }

    return errors
}