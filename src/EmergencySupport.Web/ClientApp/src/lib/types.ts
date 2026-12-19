export type Role = "Admin" | "Operator" | "Responder" | "Citizen";
export type Category = "Medical" | "Fire" | "Police" | "Accident" | "Disaster" | "Other" | "WomenChildSafety" | "MissingPerson" | "WaterRescue";
export type Priority = "Low" | "Medium" | "High" | "Critical";
export type Status = "Submitted" | "Triaged" | "Dispatched" | "EnRoute" | "OnScene" | "Resolved" | "Closed" | "Rejected" | "Cancelled";
export type Unit = "Ambulance" | "Fire" | "Police" | "Rescue";
export type Availability = "Available" | "Busy" | "OffDuty";

export interface SessionUser { id: number; name: string; email: string; role: Role; phone: string | null; address: string | null; demo: boolean; expiresAtUtc: string | null }
export interface SessionInfo { user: SessionUser | null; csrf: string; demoEnabled: boolean; today: string }
export interface Paged<T> { items: T[]; page: number; pageSize: number; total: number }

export interface IncidentListItem { id: number; reference: string; category: Category; priority: Priority; status: Status; createdAtUtc: string; address: string | null; summary: string }
export interface QueueRow { id: number; reference: string; category: Category; priority: Priority; status: Status; createdAtUtc: string; address: string | null; reporterName: string; responderName: string | null; overdue: boolean }
export interface QueueSummary { awaitingTriage: number; awaitingDispatch: number; inProgress: number; overdue: number; availableResponders: number }
export interface ResponderOption { profileId: number; name: string; unit: Unit; distanceKm: number | null; matchesCategory: boolean; lastSeen: string | null }
export interface EventDto { type: string; at: string; actor: string | null; note: string | null }
export interface ResponderView { name: string; unit: Unit; status: string; phone: string | null; lat: number | null; lon: number | null; seenAt: string | null }

export interface IncidentDetail {
  id: number; reference: string; category: Category; priority: Priority; status: Status; createdAt: string; description: string; inDanger: boolean;
  address: string | null; division: string | null; district: string | null; lat: number | null; lon: number | null; contactPhone: string | null; reporterName: string | null;
  timeline: EventDto[]; responder: ResponderView | null; assignment: { id: number; status: string } | null; canCancel: boolean; canFeedback: boolean;
  feedback: { rating: number; comment: string | null } | null; overdue: boolean; ackTargetSeconds: number; canTriage: boolean; canOffer: boolean;
  options: ResponderOption[] | null; suggestedPriority: Priority;
}

export interface MapIncident { id: number; reference: string; category: string; priority: string; status: string; lat: number; lon: number; address: string | null; summary: string; createdAtUtc: string; overdue: boolean; responder: string | null }
export interface MapResponder { id: number; name: string; unit: string; availability: string; lat: number; lon: number; seenAtUtc: string | null; job: string | null }
export interface MapSnapshot { incidents: MapIncident[]; responders: MapResponder[]; asOfUtc: string }
export interface ResponderRow { id: number; name: string; phone: string | null; unit: Unit; availability: Availability; currentReference: string | null; completedCount: number; lastLocationAtUtc: string | null }

export interface JobBrief {
  assignmentId: number; status: string; offeredAt: string; incidentId: number; reference: string; category: Category; priority: Priority; incidentStatus: Status;
  address: string | null; district: string | null; description: string; lat: number | null; lon: number | null; phone: string; reporter: string; inDanger: boolean; createdAt: string;
}
export interface ResponderHome { name: string; unit: Unit; availability: Availability; current: JobBrief | null; offers: JobBrief[]; recent: JobBrief[]; completed: number }

export interface NotificationItem { id: number; message: string; incidentId: number | null; isRead: boolean; createdAtUtc: string }
export interface District { id: string; en: string; bn: string; lat: number; lon: number }
export interface Division { id: string; en: string; bn: string; lat: number; lon: number; districts: District[] }
export interface EmergencyNumber { number: string; key: string; group: string }

export interface Counted { label: string; count: number }
export interface ReportSummary {
  days: number; total: number; open: number; finished: number; ackMinutes: number | null; dispatchMinutes: number | null; resolveMinutes: number | null;
  averageRating: number | null; ratingCount: number; byCategory: Counted[]; byPriority: Counted[]; byStatus: Counted[]; perDay: Counted[];
  responders: { name: string; unit: Unit; completed: number; averageRating: number | null }[];
}
export interface UserRow { id: number; name: string; email: string; role: Role; isActive: boolean; createdAtUtc: string; unit: Unit | null }
export interface AuditItem { at: string; actor: string | null; action: string; details: string | null }
export interface PublicStats { reports: number; helped: number; averageResponseMinutes: number | null; responders: number; districts: number; rating: number | null; asOfUtc: string }
export interface RecentItem { category: string; division: string | null; district: string | null; status: string; atUtc: string }
