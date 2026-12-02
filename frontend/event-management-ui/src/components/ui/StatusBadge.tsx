import { BookingStatus, EventStatus, type UserRole } from '../../types';

export function EventStatusBadge({ status }: { status: EventStatus }) {
  const map: Record<EventStatus, { label: string; cls: string }> = {
    [EventStatus.Draft]: { label: 'Draft', cls: 'bg-slate-100 text-slate-700 border-slate-200' },
    [EventStatus.Published]: { label: 'Published', cls: 'bg-emerald-50 text-emerald-700 border-emerald-200' },
    [EventStatus.Cancelled]: { label: 'Cancelled', cls: 'bg-rose-50 text-rose-700 border-rose-200' },
    [EventStatus.Completed]: { label: 'Completed', cls: 'bg-indigo-50 text-indigo-700 border-indigo-200' },
  };
  const info = map[status] ?? { label: 'Unknown', cls: 'bg-slate-100 text-slate-600' };
  return (
    <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium border ${info.cls}`}>
      {info.label}
    </span>
  );
}

export function BookingStatusBadge({
  status,
  waitlistPosition,
}: {
  status: BookingStatus;
  waitlistPosition?: number | null;
}) {
  const map: Record<BookingStatus, { label: string; cls: string }> = {
    [BookingStatus.Confirmed]: {
      label: 'Confirmed',
      cls: 'bg-emerald-50 text-emerald-700 border-emerald-200',
    },
    [BookingStatus.Waitlisted]: {
      label: waitlistPosition ? `Waitlisted (#${waitlistPosition})` : 'Waitlisted',
      cls: 'bg-amber-50 text-amber-700 border-amber-200',
    },
    [BookingStatus.Cancelled]: {
      label: 'Cancelled',
      cls: 'bg-rose-50 text-rose-700 border-rose-200',
    },
  };
  const info = map[status] ?? { label: 'Unknown', cls: 'bg-slate-100 text-slate-600' };
  return (
    <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium border ${info.cls}`}>
      {info.label}
    </span>
  );
}

export function RoleBadge({ role }: { role: UserRole }) {
  const map: Record<UserRole, string> = {
    SuperAdmin: 'bg-amber-50 text-amber-800 border-amber-200',
    EventOrganiser: 'bg-teal-50 text-teal-800 border-teal-200',
    Participant: 'bg-sky-50 text-sky-800 border-sky-200',
  };
  return (
    <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium border ${map[role]}`}>
      {role}
    </span>
  );
}
