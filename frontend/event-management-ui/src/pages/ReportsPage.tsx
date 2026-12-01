import { useEffect, useState } from 'react';
import { BarChart3, CheckCircle2, Download, Users, X, XCircle } from 'lucide-react';
import { extractApiError } from '../api/client';
import { reportsApi } from '../api/reportsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { AlertBanner, EmptyState, LoadingSpinner } from '../components/ui/Feedback';
import { StatCard } from '../components/ui/StatCard';
import { BookingStatusBadge, EventStatusBadge } from '../components/ui/StatusBadge';
import type { EventReportItem, ParticipantReportRow, ReportsOverviewData } from '../types';
import { formatDate, formatDateTime } from '../utils/formatters';

export function ReportsPage() {
  const [report, setReport] = useState<ReportsOverviewData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [selectedEvent, setSelectedEvent] = useState<EventReportItem | null>(null);
  const [participants, setParticipants] = useState<ParticipantReportRow[]>([]);
  const [rosterLoading, setRosterLoading] = useState(false);

  useEffect(() => {
    reportsApi
      .getOverview()
      .then(setReport)
      .catch((err) => setError(extractApiError(err, 'Failed to load reports.')))
      .finally(() => setLoading(false));
  }, []);

  const openRoster = async (ev: EventReportItem) => {
    setSelectedEvent(ev);
    setRosterLoading(true);
    try {
      const rows = await reportsApi.getEventParticipants(ev.eventId);
      setParticipants(rows);
    } catch (err) {
      setError(extractApiError(err, 'Failed to load participant list.'));
      setSelectedEvent(null);
    } finally {
      setRosterLoading(false);
    }
  };

  const exportCsv = () => {
    if (!selectedEvent || participants.length === 0) return;
    const headers = ['BookingReference', 'Name', 'Email', 'Department', 'BookingStatus', 'AttendanceStatus', 'BookedAt'];
    const csvRows = [
      headers.join(','),
      ...participants.map((p) =>
        [
          p.bookingReference,
          `"${p.participantName.replace(/"/g, '""')}"`,
          p.participantEmail,
          `"${(p.department ?? '').replace(/"/g, '""')}"`,
          p.bookingStatusName,
          p.attendanceStatusName,
          p.bookedAt,
        ].join(',')
      ),
    ];
    const blob = new Blob([csvRows.join('\n')], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `${selectedEvent.title.replace(/[^a-z0-9]+/gi, '_')}_participants.csv`;
    link.click();
    URL.revokeObjectURL(url);
  };

  return (
    <DashboardLayout>
      <div className="space-y-6">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Reports &amp; Analytics</h1>
          <p className="text-sm text-slate-500">
            Event-wise registrations, attendance, cancellations, waitlists, and capacity utilisation.
          </p>
        </div>

        {error && <AlertBanner variant="error" message={error} onDismiss={() => setError(null)} />}

        {loading ? (
          <LoadingSpinner label="Generating analytics report..." />
        ) : !report || report.eventReports.length === 0 ? (
          <EmptyState
            title="No event data yet"
            description="Create and publish events to view registration, attendance, and capacity reports."
          />
        ) : (
          <>
            <div className="grid sm:grid-cols-2 lg:grid-cols-4 gap-4">
              <StatCard
                title="Confirmed Bookings"
                value={report.totalConfirmedBookings}
                subtitle={`${report.totalWaitlistedBookings} waitlisted`}
                icon={<Users className="w-5 h-5" />}
              />
              <StatCard
                title="Attendance Present"
                value={report.totalPresent}
                subtitle={`${report.totalAbsent} absent`}
                icon={<CheckCircle2 className="w-5 h-5" />}
                accentClass="bg-emerald-50 text-emerald-600"
              />
              <StatCard
                title="Cancelled Bookings"
                value={report.totalCancelledBookings}
                icon={<XCircle className="w-5 h-5" />}
                accentClass="bg-rose-50 text-rose-600"
              />
              <StatCard
                title="Overall Utilisation"
                value={`${report.overallCapacityUtilisationPercent}%`}
                subtitle={`Across ${report.totalEvents} event(s)`}
                icon={<BarChart3 className="w-5 h-5" />}
                accentClass="bg-purple-50 text-purple-600"
              />
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-5 overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead className="text-xs uppercase text-slate-500 border-b border-slate-200">
                  <tr>
                    <th className="py-3 pr-4">Event</th>
                    <th className="py-3 pr-4">Date</th>
                    <th className="py-3 pr-4">Status</th>
                    <th className="py-3 pr-4">Confirmed / Cap</th>
                    <th className="py-3 pr-4">Waitlist</th>
                    <th className="py-3 pr-4">Cancelled</th>
                    <th className="py-3 pr-4">Attendance (P/A)</th>
                    <th className="py-3 pr-4">Utilisation</th>
                    <th className="py-3 text-right">Roster</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {report.eventReports.map((ev) => (
                    <tr key={ev.eventId} className="hover:bg-slate-50">
                      <td className="py-3 pr-4">
                        <p className="font-semibold text-slate-900">{ev.title}</p>
                        <p className="text-xs text-slate-500">{ev.categoryName}</p>
                      </td>
                      <td className="py-3 pr-4 text-slate-600">{formatDate(ev.eventDate)}</td>
                      <td className="py-3 pr-4">
                        <EventStatusBadge status={ev.status} />
                      </td>
                      <td className="py-3 pr-4 text-slate-700">
                        {ev.confirmedCount} / {ev.maxCapacity}
                      </td>
                      <td className="py-3 pr-4 text-amber-700 font-medium">{ev.waitlistedCount}</td>
                      <td className="py-3 pr-4 text-rose-700 font-medium">{ev.cancelledCount}</td>
                      <td className="py-3 pr-4 text-slate-700">
                        {ev.presentCount} / {ev.absentCount}
                      </td>
                      <td className="py-3 pr-4 font-semibold text-indigo-700">
                        {ev.capacityUtilisationPercent}%
                      </td>
                      <td className="py-3 text-right">
                        <button
                          type="button"
                          onClick={() => openRoster(ev)}
                          className="text-xs font-semibold text-indigo-600 hover:underline cursor-pointer"
                        >
                          Participants
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
      </div>

      {/* Participant Roster Modal */}
      {selectedEvent && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4">
          <div className="bg-white rounded-2xl border border-slate-200 shadow-xl max-w-4xl w-full max-h-[85vh] flex flex-col">
            <div className="p-5 border-b border-slate-200 flex items-center justify-between gap-4">
              <div>
                <h2 className="text-lg font-bold text-slate-900">{selectedEvent.title}</h2>
                <p className="text-xs text-slate-500">Participant &amp; Attendance Roster</p>
              </div>
              <div className="flex items-center gap-2">
                {participants.length > 0 && (
                  <button
                    type="button"
                    onClick={exportCsv}
                    className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl bg-indigo-600 text-white text-xs font-semibold hover:bg-indigo-700 cursor-pointer"
                  >
                    <Download className="w-3.5 h-3.5" />
                    Export CSV
                  </button>
                )}
                <button
                  type="button"
                  onClick={() => setSelectedEvent(null)}
                  className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 cursor-pointer"
                >
                  <X className="w-5 h-5" />
                </button>
              </div>
            </div>

            <div className="p-5 overflow-y-auto flex-1">
              {rosterLoading ? (
                <LoadingSpinner label="Loading participant list..." />
              ) : participants.length === 0 ? (
                <EmptyState
                  title="No participants yet"
                  description="No bookings have been placed for this event."
                />
              ) : (
                <table className="w-full text-sm text-left">
                  <thead className="text-xs uppercase text-slate-500 border-b border-slate-200">
                    <tr>
                      <th className="py-2.5 pr-4">Participant</th>
                      <th className="py-2.5 pr-4">Department</th>
                      <th className="py-2.5 pr-4">Ref</th>
                      <th className="py-2.5 pr-4">Booking</th>
                      <th className="py-2.5 pr-4">Attendance</th>
                      <th className="py-2.5">Booked At</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {participants.map((p) => (
                      <tr key={p.bookingId}>
                        <td className="py-2.5 pr-4">
                          <p className="font-semibold text-slate-900">{p.participantName}</p>
                          <p className="text-xs text-slate-500">{p.participantEmail}</p>
                        </td>
                        <td className="py-2.5 pr-4 text-slate-600">{p.department || '—'}</td>
                        <td className="py-2.5 pr-4 font-mono text-xs">{p.bookingReference}</td>
                        <td className="py-2.5 pr-4">
                          <BookingStatusBadge
                            status={p.bookingStatus}
                            waitlistPosition={p.waitlistPosition}
                          />
                        </td>
                        <td className="py-2.5 pr-4 text-xs font-medium text-slate-700">
                          {p.attendanceStatusName}
                        </td>
                        <td className="py-2.5 text-xs text-slate-500">{formatDateTime(p.bookedAt)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </div>
          </div>
        </div>
      )}
    </DashboardLayout>
  );
}
