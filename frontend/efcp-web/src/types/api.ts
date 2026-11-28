export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface AuthenticatedUser {
  userId: string;
  tenantId: string;
  tenantSlug: string;
  email: string;
  fullName: string;
  departmentId: string | null;
  roles: string[];
  permissions: string[];
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  user: AuthenticatedUser;
}

export interface TenantSettings {
  id: string;
  name: string;
  slug: string;
  gstStateCode: string;
  currency: string;
  fiscalYearStartMonth: number;
  status: string;
}

export interface Department {
  id: string;
  name: string;
  code: string;
  managerUserId: string | null;
  isActive: boolean;
  createdAtUtc: string;
}

export interface UserItem {
  id: string;
  email: string;
  fullName: string;
  departmentId: string | null;
  departmentName: string | null;
  isActive: boolean;
  lastLoginAtUtc: string | null;
  roles: string[];
  invitationEmailSent?: boolean;
}

export interface RoleItem {
  id: string;
  name: string;
  description: string;
  isSystemRole: boolean;
  permissions: string[];
}

export interface AuditLogItem {
  id: string;
  actorUserId: string | null;
  sourceService: string;
  action: string;
  entityType: string;
  entityId: string;
  beforeJson: string | null;
  afterJson: string | null;
  correlationId: string;
  occurredAtUtc: string;
}

export interface NotificationItem {
  id: string;
  title: string;
  message: string;
  channel: string;
  referenceType: string | null;
  referenceId: string | null;
  isRead: boolean;
  readAtUtc: string | null;
  createdAtUtc: string;
}

export interface SubscriptionPlan {
  id: string;
  code: string;
  name: string;
  monthlyPrice: number;
  maxUsers: number;
  maxMonthlyInvoices: number;
  maxStorageMb: number;
  advancedWorkflowEnabled: boolean;
}

export interface TenantSubscription {
  id: string;
  tenantId: string;
  planCode: string;
  planName: string;
  status: string;
  trialEndsAtUtc: string | null;
  currentPeriodStartUtc: string;
  currentPeriodEndUtc: string;
  maxUsers: number;
  maxMonthlyInvoices: number;
  maxStorageMb: number;
  advancedWorkflowEnabled: boolean;
}

export interface Vendor {
  id: string;
  legalName: string;
  gstin: string;
  pan: string;
  stateCode: string;
  contactEmail: string;
  contactPhone: string | null;
  bankAccountNumberMasked: string | null;
  ifscCode: string | null;
  verificationStatus: string;
  verificationRemarks: string | null;
  isActive: boolean;
  createdAtUtc: string;
}

export interface InvoiceSummary {
  id: string;
  vendorId: string;
  vendorName: string;
  departmentId: string | null;
  invoiceNumber: string;
  invoiceDate: string;
  dueDate: string;
  status: string;
  subTotal: number;
  totalTax: number;
  grandTotal: number;
  currency: string;
  createdAtUtc: string;
}

export interface InvoiceItemDto {
  id: string;
  description: string;
  hsnSacCode: string | null;
  quantity: number;
  unitPrice: number;
  discountAmount: number;
  gstRatePercent: number;
  taxableAmount: number;
  taxAmount: number;
}

export interface InvoiceTaxDto {
  taxType: string;
  ratePercent: number;
  taxableAmount: number;
  taxAmount: number;
}

export interface InvoiceDetail {
  id: string;
  vendorId: string;
  vendorName: string;
  vendorStateCode: string;
  departmentId: string | null;
  createdByUserId: string;
  submittedByUserId: string | null;
  invoiceNumber: string;
  invoiceDate: string;
  dueDate: string;
  status: string;
  subTotal: number;
  totalTax: number;
  grandTotal: number;
  currency: string;
  notes: string | null;
  rejectionReason: string | null;
  submittedAtUtc: string | null;
  items: InvoiceItemDto[];
  taxes: InvoiceTaxDto[];
}

export interface ApprovalStepDto {
  stepId: string;
  invoiceId: string;
  invoiceNumber: string;
  vendorName: string;
  grandTotal: number;
  currency: string;
  stepOrder: number;
  requiredRoleName: string;
  assignedUserId: string | null;
  delegatedToUserId: string | null;
  isParallelGroup: boolean;
  status: string;
  dueAtUtc: string | null;
}

export interface ApprovalHistoryItem {
  actionId: string;
  approvalStepId: string;
  invoiceId: string;
  invoiceNumber: string;
  stepOrder: number;
  actorUserId: string;
  decision: string;
  comment: string | null;
  actedAtUtc: string;
}

export interface PaymentItem {
  id: string;
  invoiceId: string;
  invoiceNumber: string;
  amount: number;
  paymentMethod: string;
  paymentReference: string;
  status: string;
  paidAtUtc: string;
  recordedByUserId: string;
}

export interface DocumentItem {
  id: string;
  invoiceId: string | null;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedByUserId: string;
  createdAtUtc: string;
}

export interface FinancialSummaryReport {
  totalInvoices: number;
  draftInvoices: number;
  pendingInvoices: number;
  approvedInvoices: number;
  rejectedInvoices: number;
  paidInvoices: number;
  totalApprovedSpend: number;
  totalPaidSpend: number;
  averageApprovalTurnaroundHours: number;
  monthlySpending: { month: string; totalAmount: number; invoiceCount: number }[];
  departmentSpending: { departmentId: string | null; departmentName: string; totalAmount: number; invoiceCount: number }[];
  vendorSpending: { vendorId: string; vendorName: string; totalAmount: number; invoiceCount: number }[];
}

export interface GstSummaryRow {
  taxType: string;
  ratePercent: number;
  taxableAmount: number;
  taxAmount: number;
}
