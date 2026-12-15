/* eslint-disable */
/* tslint:disable */
// @ts-nocheck
/*
 * ---------------------------------------------------------------
 * ## THIS FILE WAS GENERATED VIA SWAGGER-TYPESCRIPT-API        ##
 * ##                                                           ##
 * ## AUTHOR: acacode                                           ##
 * ## SOURCE: https://github.com/acacode/swagger-typescript-api ##
 * ---------------------------------------------------------------
 */

export interface ApprovalDto {
  /**
   * @format guid
   * @minLength 1
   */
  id: string;
  /** @minLength 1 */
  employeeName: string;
  /** @minLength 1 */
  account: string;
  /** @format date */
  fromDate: string;
  /** @format date */
  toDate: string;
  /** @format decimal */
  hours: number;
  /** @minLength 1 */
  status: string;
  comment?: string | null;
  /** @format date-time */
  decidedAt?: string | null;
  decisionComment?: string | null;
  /** @format time */
  fromTime?: string | null;
  /** @format time */
  toTime?: string | null;
}

export interface ProblemDetails {
  type?: string | null;
  title?: string | null;
  /** @format int32 */
  status?: number | null;
  detail?: string | null;
  instance?: string | null;
  [key: string]: any;
}

export interface DenyRequestDto {
  comment?: string | null;
}

export interface LoginRequest {
  email?: string;
  password?: string;
}

export interface ChangePasswordRequest {
  currentPassword?: string;
  newPassword?: string;
}

export interface BalanceDto {
  /** @format date */
  date?: string;
  weeks1To5?: AccountBalanceDto;
  week6?: AccountBalanceDto;
}

export interface AccountBalanceDto {
  /** @format decimal */
  earned?: number;
  /** @format decimal */
  used?: number;
  /** @format decimal */
  pending?: number;
  /** @format decimal */
  available?: number;
  /** @format date */
  nextExpiry?: string | null;
}

export interface LiabilityDto {
  /** @format date */
  date?: string;
  employees?: EmployeeLiabilityDto[];
  /** @format decimal */
  totalWeeks1To5Hours?: number;
  /** @format decimal */
  totalWeek6Hours?: number;
}

export interface EmployeeLiabilityDto {
  /** @format guid */
  userId?: string;
  fullName?: string;
  /** @format decimal */
  weeks1To5Hours?: number;
  /** @format decimal */
  week6Hours?: number;
}

export interface LedgerDto {
  /** @format date */
  upTo?: string;
  weeks1To5?: LedgerMonthDto[];
  week6?: LedgerMonthDto[];
}

export interface LedgerMonthDto {
  /** @format date */
  month?: string;
  /** @format decimal */
  earned?: number;
  /** @format decimal */
  used?: number;
  /** @format decimal */
  expired?: number;
  /** @format decimal */
  transferred?: number;
  /** @format decimal */
  balance?: number;
}

export interface CancellationRequestDto {
  /** @format guid */
  id?: string;
  /** @format guid */
  holidayRequestId?: string;
  employeeName?: string;
  account?: string;
  /** @format date */
  fromDate?: string;
  /** @format date */
  toDate?: string;
  /** @format decimal */
  hours?: number;
  status?: string;
  /** @format date-time */
  createdAt?: string;
  /** @format date-time */
  decidedAt?: string | null;
  decisionComment?: string | null;
}

export interface HolidayRequestDto {
  /**
   * @format guid
   * @minLength 1
   */
  id: string;
  /** @minLength 1 */
  account: string;
  /** @format date */
  fromDate: string;
  /** @format date */
  toDate: string;
  /** @format decimal */
  hours: number;
  /** @minLength 1 */
  status: string;
  comment?: string | null;
  decisionComment?: string | null;
  /** @format time */
  fromTime?: string | null;
  /** @format time */
  toTime?: string | null;
  cancellationStatus?: string | null;
  cancellationReason?: string | null;
}

export interface CreateHolidayRequestDto {
  account?: string;
  /** @format date */
  fromDate?: string;
  /** @format date */
  toDate?: string;
  comment?: string | null;
  /** @format time */
  fromTime?: string | null;
  /** @format time */
  toTime?: string | null;
}

export interface HolidayRuleDto {
  /** @format guid */
  id?: string;
  key?: string;
  /** @format decimal */
  value?: number;
  /** @format date */
  validFrom?: string;
  /** @format date */
  validTo?: string | null;
  isCurrent?: boolean;
}

export interface CreateHolidayRuleDto {
  key?: string;
  /** @format decimal */
  value?: number;
  /** @format date */
  validFrom?: string;
}

export interface ApplyHolidayPresetDto {
  preset?: string;
  /** @format date */
  validFrom?: string;
}

export interface PublicHolidayDto {
  /** @format guid */
  id?: string;
  /** @format date */
  date?: string;
  name?: string;
  kind?: string;
}

export interface ImportResultDto {
  /** @format int32 */
  added?: number;
}

export interface CreateCompanyDayDto {
  /** @format date */
  date?: string;
  name?: string;
}

export interface TeamMemberDto {
  /**
   * @format guid
   * @minLength 1
   */
  id: string;
  /** @minLength 1 */
  fullName: string;
  absences: TeamAbsenceDto[];
}

export interface TeamAbsenceDto {
  /** @format date */
  fromDate: string;
  /** @format date */
  toDate: string;
  /** @minLength 1 */
  status: string;
}

export interface TransferRequestDto {
  /** @format guid */
  id?: string;
  employeeName?: string;
  account?: string;
  /** @format decimal */
  hours?: number;
  /** @format date */
  expiresOn?: string;
  status?: string;
  /** @format date-time */
  createdAt?: string;
  /** @format date-time */
  decidedAt?: string | null;
  decisionComment?: string | null;
}

export interface CreateTransferRequestDto {
  account?: string;
  /** @format decimal */
  hours?: number;
}

export interface UserDto {
  /**
   * @format guid
   * @minLength 1
   */
  id: string;
  /** @minLength 1 */
  fullName: string;
  /** @minLength 1 */
  email: string;
  /** @minLength 1 */
  role: string;
  /** @format date */
  employmentStart: string;
  /** @format decimal */
  weeklyHours: number;
}

export interface CreateUserDto {
  fullName?: string;
  email?: string;
  role?: string;
  /** @format date */
  employmentStart?: string;
  temporaryPassword?: string;
  schedule?: WeekScheduleInputDto;
}

export interface WeekScheduleInputDto {
  monday?: WeekdayHoursInputDto | null;
  tuesday?: WeekdayHoursInputDto | null;
  wednesday?: WeekdayHoursInputDto | null;
  thursday?: WeekdayHoursInputDto | null;
  friday?: WeekdayHoursInputDto | null;
}

export interface WeekdayHoursInputDto {
  from?: string;
  to?: string;
}

export interface WorkScheduleDto {
  /**
   * @format guid
   * @minLength 1
   */
  id: string;
  /** @format date */
  validFrom: string;
  /** @format date */
  validTo?: string | null;
  isCurrent: boolean;
  monday?: WeekdayHoursDto | null;
  tuesday?: WeekdayHoursDto | null;
  wednesday?: WeekdayHoursDto | null;
  thursday?: WeekdayHoursDto | null;
  friday?: WeekdayHoursDto | null;
}

export interface WeekdayHoursDto {
  /** @minLength 1 */
  from: string;
  /** @minLength 1 */
  to: string;
}

export interface CreateWorkScheduleDto {
  /** @format date */
  validFrom?: string;
  monday?: WeekdayHoursInputDto | null;
  tuesday?: WeekdayHoursInputDto | null;
  wednesday?: WeekdayHoursInputDto | null;
  thursday?: WeekdayHoursInputDto | null;
  friday?: WeekdayHoursInputDto | null;
}

export type QueryParamsType = Record<string | number, any>;
export type ResponseFormat = keyof Omit<Body, "body" | "bodyUsed">;

export interface FullRequestParams extends Omit<RequestInit, "body"> {
  /** set parameter to `true` for call `securityWorker` for this request */
  secure?: boolean;
  /** request path */
  path: string;
  /** content type of request body */
  type?: ContentType;
  /** query params */
  query?: QueryParamsType;
  /** format of response (i.e. response.json() -> format: "json") */
  format?: ResponseFormat;
  /** request body */
  body?: unknown;
  /** base url */
  baseUrl?: string;
  /** request cancellation token */
  cancelToken?: CancelToken;
}

export type RequestParams = Omit<
  FullRequestParams,
  "body" | "method" | "query" | "path"
>;

export interface ApiConfig<SecurityDataType = unknown> {
  baseUrl?: string;
  baseApiParams?: Omit<RequestParams, "baseUrl" | "cancelToken" | "signal">;
  securityWorker?: (
    securityData: SecurityDataType | null,
  ) => Promise<RequestParams | void> | RequestParams | void;
  customFetch?: typeof fetch;
}

export interface HttpResponse<D extends unknown, E extends unknown = unknown>
  extends Response {
  data: D;
  error: E;
}

type CancelToken = Symbol | string | number;

export enum ContentType {
  Json = "application/json",
  JsonApi = "application/vnd.api+json",
  FormData = "multipart/form-data",
  UrlEncoded = "application/x-www-form-urlencoded",
  Text = "text/plain",
}

export class HttpClient<SecurityDataType = unknown> {
  public baseUrl: string = "http://localhost:5228";
  private securityData: SecurityDataType | null = null;
  private securityWorker?: ApiConfig<SecurityDataType>["securityWorker"];
  private abortControllers = new Map<CancelToken, AbortController>();
  private customFetch = (...fetchParams: Parameters<typeof fetch>) =>
    fetch(...fetchParams);

  private baseApiParams: RequestParams = {
    credentials: "same-origin",
    headers: {},
    redirect: "follow",
    referrerPolicy: "no-referrer",
  };

  constructor(apiConfig: ApiConfig<SecurityDataType> = {}) {
    Object.assign(this, apiConfig);
  }

  public setSecurityData = (data: SecurityDataType | null) => {
    this.securityData = data;
  };

  protected encodeQueryParam(key: string, value: any) {
    const encodedKey = encodeURIComponent(key);
    return `${encodedKey}=${encodeURIComponent(typeof value === "number" ? value : `${value}`)}`;
  }

  protected addQueryParam(query: QueryParamsType, key: string) {
    return this.encodeQueryParam(key, query[key]);
  }

  protected addArrayQueryParam(query: QueryParamsType, key: string) {
    const value = query[key];
    return value.map((v: any) => this.encodeQueryParam(key, v)).join("&");
  }

  protected toQueryString(rawQuery?: QueryParamsType): string {
    const query = rawQuery || {};
    const keys = Object.keys(query).filter(
      (key) => "undefined" !== typeof query[key],
    );
    return keys
      .map((key) =>
        Array.isArray(query[key])
          ? this.addArrayQueryParam(query, key)
          : this.addQueryParam(query, key),
      )
      .join("&");
  }

  protected addQueryParams(rawQuery?: QueryParamsType): string {
    const queryString = this.toQueryString(rawQuery);
    return queryString ? `?${queryString}` : "";
  }

  private contentFormatters: Record<ContentType, (input: any) => any> = {
    [ContentType.Json]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.JsonApi]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.Text]: (input: any) =>
      input !== null && typeof input !== "string"
        ? JSON.stringify(input)
        : input,
    [ContentType.FormData]: (input: any) => {
      if (input instanceof FormData) {
        return input;
      }

      return Object.keys(input || {}).reduce((formData, key) => {
        const property = input[key];
        formData.append(
          key,
          property instanceof Blob
            ? property
            : typeof property === "object" && property !== null
              ? JSON.stringify(property)
              : `${property}`,
        );
        return formData;
      }, new FormData());
    },
    [ContentType.UrlEncoded]: (input: any) => this.toQueryString(input),
  };

  protected mergeRequestParams(
    params1: RequestParams,
    params2?: RequestParams,
  ): RequestParams {
    return {
      ...this.baseApiParams,
      ...params1,
      ...(params2 || {}),
      headers: {
        ...(this.baseApiParams.headers || {}),
        ...(params1.headers || {}),
        ...((params2 && params2.headers) || {}),
      },
    };
  }

  protected createAbortSignal = (
    cancelToken: CancelToken,
  ): AbortSignal | undefined => {
    if (this.abortControllers.has(cancelToken)) {
      const abortController = this.abortControllers.get(cancelToken);
      if (abortController) {
        return abortController.signal;
      }
      return void 0;
    }

    const abortController = new AbortController();
    this.abortControllers.set(cancelToken, abortController);
    return abortController.signal;
  };

  public abortRequest = (cancelToken: CancelToken) => {
    const abortController = this.abortControllers.get(cancelToken);

    if (abortController) {
      abortController.abort();
      this.abortControllers.delete(cancelToken);
    }
  };

  public request = async <T = any, E = any>({
    body,
    secure,
    path,
    type,
    query,
    format,
    baseUrl,
    cancelToken,
    ...params
  }: FullRequestParams): Promise<HttpResponse<T, E>> => {
    const secureParams =
      ((typeof secure === "boolean" ? secure : this.baseApiParams.secure) &&
        this.securityWorker &&
        (await this.securityWorker(this.securityData))) ||
      {};
    const requestParams = this.mergeRequestParams(params, secureParams);
    const queryString = query && this.toQueryString(query);
    const payloadFormatter = this.contentFormatters[type || ContentType.Json];
    const responseFormat = format || requestParams.format;

    return this.customFetch(
      `${baseUrl || this.baseUrl || ""}${path}${queryString ? `?${queryString}` : ""}`,
      {
        ...requestParams,
        headers: {
          ...(requestParams.headers || {}),
          ...(type && type !== ContentType.FormData
            ? { "Content-Type": type }
            : {}),
        },
        signal:
          (cancelToken
            ? this.createAbortSignal(cancelToken)
            : requestParams.signal) || null,
        body:
          typeof body === "undefined" || body === null
            ? null
            : payloadFormatter(body),
      },
    ).then(async (response) => {
      const r = response as HttpResponse<T, E>;
      r.data = null as unknown as T;
      r.error = null as unknown as E;

      const responseToParse = responseFormat ? response.clone() : response;
      const data = !responseFormat
        ? r
        : await responseToParse[responseFormat]()
            .then((data) => {
              if (r.ok) {
                r.data = data;
              } else {
                r.error = data;
              }
              return r;
            })
            .catch((e) => {
              r.error = e;
              return r;
            });

      if (cancelToken) {
        this.abortControllers.delete(cancelToken);
      }

      if (!response.ok) throw data;
      return data;
    });
  };
}

/**
 * @title Holiday Planner API
 * @version v1
 * @baseUrl http://localhost:5228
 */
export class Api<
  SecurityDataType extends unknown,
> extends HttpClient<SecurityDataType> {
  api = {
    /**
     * No description
     *
     * @tags Approvals
     * @name ApprovalsGet
     * @request GET:/api/approvals
     */
    approvalsGet: (
      query?: {
        /** @default "pending" */
        status?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<ApprovalDto[], ProblemDetails>({
        path: `/api/approvals`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Approvals
     * @name ApprovalsApprove
     * @request POST:/api/approvals/{id}/approve
     */
    approvalsApprove: (id: string, params: RequestParams = {}) =>
      this.request<void, ProblemDetails>({
        path: `/api/approvals/${id}/approve`,
        method: "POST",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Approvals
     * @name ApprovalsDeny
     * @request POST:/api/approvals/{id}/deny
     */
    approvalsDeny: (
      id: string,
      data: DenyRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<void, ProblemDetails>({
        path: `/api/approvals/${id}/deny`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags Auth
     * @name AuthLogin
     * @request POST:/api/auth/login
     */
    authLogin: (data: LoginRequest, params: RequestParams = {}) =>
      this.request<Blob, any>({
        path: `/api/auth/login`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags Auth
     * @name AuthGetCurrentUser
     * @request GET:/api/auth/me
     */
    authGetCurrentUser: (params: RequestParams = {}) =>
      this.request<Blob, any>({
        path: `/api/auth/me`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Auth
     * @name AuthChangePassword
     * @request POST:/api/auth/change-password
     */
    authChangePassword: (
      data: ChangePasswordRequest,
      params: RequestParams = {},
    ) =>
      this.request<Blob, any>({
        path: `/api/auth/change-password`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balance
     * @name BalanceGetMine
     * @request GET:/api/me/balance
     */
    balanceGetMine: (
      query?: {
        /** @format date */
        date?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<BalanceDto, any>({
        path: `/api/me/balance`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balance
     * @name BalanceGetForUser
     * @request GET:/api/users/{id}/balance
     */
    balanceGetForUser: (
      id: string,
      query?: {
        /** @format date */
        date?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<BalanceDto, any>({
        path: `/api/users/${id}/balance`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balance
     * @name BalanceGetLiability
     * @request GET:/api/liability
     */
    balanceGetLiability: (
      query?: {
        /** @format date */
        date?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<LiabilityDto, any>({
        path: `/api/liability`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balance
     * @name BalanceGetMyLedger
     * @request GET:/api/me/ledger
     */
    balanceGetMyLedger: (
      query?: {
        /** @format date */
        to?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<LedgerDto, any>({
        path: `/api/me/ledger`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balance
     * @name BalanceGetLedgerForUser
     * @request GET:/api/users/{id}/ledger
     */
    balanceGetLedgerForUser: (
      id: string,
      query?: {
        /** @format date */
        to?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<LedgerDto, any>({
        path: `/api/users/${id}/ledger`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags CancellationRequests
     * @name CancellationRequestsGet
     * @request GET:/api/cancellation-requests
     */
    cancellationRequestsGet: (
      query?: {
        /** @default "pending" */
        status?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<CancellationRequestDto[], ProblemDetails>({
        path: `/api/cancellation-requests`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags CancellationRequests
     * @name CancellationRequestsApprove
     * @request POST:/api/cancellation-requests/{id}/approve
     */
    cancellationRequestsApprove: (id: string, params: RequestParams = {}) =>
      this.request<void, ProblemDetails>({
        path: `/api/cancellation-requests/${id}/approve`,
        method: "POST",
        ...params,
      }),

    /**
     * No description
     *
     * @tags CancellationRequests
     * @name CancellationRequestsDeny
     * @request POST:/api/cancellation-requests/{id}/deny
     */
    cancellationRequestsDeny: (
      id: string,
      data: DenyRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<void, ProblemDetails>({
        path: `/api/cancellation-requests/${id}/deny`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags Health
     * @name HealthCheckDatabase
     * @request GET:/api/Health/db
     */
    healthCheckDatabase: (params: RequestParams = {}) =>
      this.request<Blob, any>({
        path: `/api/Health/db`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsGetMine
     * @request GET:/api/holiday-requests/mine
     */
    holidayRequestsGetMine: (params: RequestParams = {}) =>
      this.request<HolidayRequestDto[], any>({
        path: `/api/holiday-requests/mine`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsCreate
     * @request POST:/api/holiday-requests
     */
    holidayRequestsCreate: (
      data: CreateHolidayRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayRequestDto, ProblemDetails>({
        path: `/api/holiday-requests`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsCancel
     * @request POST:/api/holiday-requests/{id}/cancel
     */
    holidayRequestsCancel: (id: string, params: RequestParams = {}) =>
      this.request<void, ProblemDetails>({
        path: `/api/holiday-requests/${id}/cancel`,
        method: "POST",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsRequestCancellation
     * @request POST:/api/holiday-requests/{id}/cancellation-request
     */
    holidayRequestsRequestCancellation: (
      id: string,
      params: RequestParams = {},
    ) =>
      this.request<void, ProblemDetails>({
        path: `/api/holiday-requests/${id}/cancellation-request`,
        method: "POST",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRules
     * @name HolidayRulesGetAll
     * @request GET:/api/holiday-rules
     */
    holidayRulesGetAll: (params: RequestParams = {}) =>
      this.request<HolidayRuleDto[], any>({
        path: `/api/holiday-rules`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRules
     * @name HolidayRulesAdd
     * @request POST:/api/holiday-rules
     */
    holidayRulesAdd: (data: CreateHolidayRuleDto, params: RequestParams = {}) =>
      this.request<HolidayRuleDto, ProblemDetails>({
        path: `/api/holiday-rules`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRules
     * @name HolidayRulesApplyPreset
     * @request POST:/api/holiday-rules/preset
     */
    holidayRulesApplyPreset: (
      data: ApplyHolidayPresetDto,
      params: RequestParams = {},
    ) =>
      this.request<void, ProblemDetails>({
        path: `/api/holiday-rules/preset`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags PublicHolidays
     * @name PublicHolidaysGet
     * @request GET:/api/public-holidays
     */
    publicHolidaysGet: (
      query?: {
        /** @format int32 */
        year?: number;
      },
      params: RequestParams = {},
    ) =>
      this.request<PublicHolidayDto[], any>({
        path: `/api/public-holidays`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags PublicHolidays
     * @name PublicHolidaysImport
     * @request POST:/api/public-holidays/import
     */
    publicHolidaysImport: (
      query?: {
        /** @format int32 */
        year?: number;
      },
      params: RequestParams = {},
    ) =>
      this.request<ImportResultDto, any>({
        path: `/api/public-holidays/import`,
        method: "POST",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags PublicHolidays
     * @name PublicHolidaysAddCompanyDay
     * @request POST:/api/public-holidays/company
     */
    publicHolidaysAddCompanyDay: (
      data: CreateCompanyDayDto,
      params: RequestParams = {},
    ) =>
      this.request<PublicHolidayDto, ProblemDetails>({
        path: `/api/public-holidays/company`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags PublicHolidays
     * @name PublicHolidaysDeleteCompanyDay
     * @request DELETE:/api/public-holidays/{id}
     */
    publicHolidaysDeleteCompanyDay: (id: string, params: RequestParams = {}) =>
      this.request<void, ProblemDetails>({
        path: `/api/public-holidays/${id}`,
        method: "DELETE",
        ...params,
      }),

    /**
     * No description
     *
     * @tags TeamCalendar
     * @name TeamCalendarGet
     * @request GET:/api/team-calendar
     */
    teamCalendarGet: (
      query?: {
        /** @format date */
        from?: string;
        /** @format date */
        to?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<TeamMemberDto[], ProblemDetails>({
        path: `/api/team-calendar`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags TransferRequests
     * @name TransferRequestsMine
     * @request GET:/api/transfer-requests/mine
     */
    transferRequestsMine: (params: RequestParams = {}) =>
      this.request<TransferRequestDto[], any>({
        path: `/api/transfer-requests/mine`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags TransferRequests
     * @name TransferRequestsCreate
     * @request POST:/api/transfer-requests
     */
    transferRequestsCreate: (
      data: CreateTransferRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<TransferRequestDto, ProblemDetails>({
        path: `/api/transfer-requests`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags TransferRequests
     * @name TransferRequestsList
     * @request GET:/api/transfer-requests
     */
    transferRequestsList: (
      query?: {
        status?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<TransferRequestDto[], any>({
        path: `/api/transfer-requests`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags TransferRequests
     * @name TransferRequestsApprove
     * @request POST:/api/transfer-requests/{id}/approve
     */
    transferRequestsApprove: (id: string, params: RequestParams = {}) =>
      this.request<Blob, any>({
        path: `/api/transfer-requests/${id}/approve`,
        method: "POST",
        ...params,
      }),

    /**
     * No description
     *
     * @tags TransferRequests
     * @name TransferRequestsDeny
     * @request POST:/api/transfer-requests/{id}/deny
     */
    transferRequestsDeny: (
      id: string,
      data: DenyRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<Blob, any>({
        path: `/api/transfer-requests/${id}/deny`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags Users
     * @name UsersGetAll
     * @request GET:/api/users
     */
    usersGetAll: (params: RequestParams = {}) =>
      this.request<UserDto[], any>({
        path: `/api/users`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Users
     * @name UsersCreate
     * @request POST:/api/users
     */
    usersCreate: (data: CreateUserDto, params: RequestParams = {}) =>
      this.request<UserDto, ProblemDetails>({
        path: `/api/users`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags WorkSchedules
     * @name WorkSchedulesGet
     * @request GET:/api/users/{userId}/work-schedules
     */
    workSchedulesGet: (userId: string, params: RequestParams = {}) =>
      this.request<WorkScheduleDto[], ProblemDetails>({
        path: `/api/users/${userId}/work-schedules`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags WorkSchedules
     * @name WorkSchedulesCreate
     * @request POST:/api/users/{userId}/work-schedules
     */
    workSchedulesCreate: (
      userId: string,
      data: CreateWorkScheduleDto,
      params: RequestParams = {},
    ) =>
      this.request<WorkScheduleDto, ProblemDetails>({
        path: `/api/users/${userId}/work-schedules`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags WorkSchedules
     * @name WorkSchedulesGetMine
     * @request GET:/api/me/work-schedules
     */
    workSchedulesGetMine: (params: RequestParams = {}) =>
      this.request<WorkScheduleDto[], any>({
        path: `/api/me/work-schedules`,
        method: "GET",
        format: "json",
        ...params,
      }),
  };
}
