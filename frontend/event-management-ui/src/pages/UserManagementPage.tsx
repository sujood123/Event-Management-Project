import { useCallback, useEffect, useState } from 'react';
import { Search } from 'lucide-react';
import { extractApiError } from '../api/client';
import { usersApi } from '../api/usersApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { AlertBanner, EmptyState, LoadingSpinner } from '../components/ui/Feedback';
import { Pagination } from '../components/ui/Pagination';
import { RoleBadge } from '../components/ui/StatusBadge';
import { useAuth } from '../context/AuthContext';
import type { PagedResult, UserProfile, UserRole } from '../types';

export function UserManagementPage() {
  const { user: currentUser } = useAuth();
  const [data, setData] = useState<PagedResult<UserProfile> | null>(null);
  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState<UserRole | ''>('');
  const [activeFilter, setActiveFilter] = useState<'' | 'true' | 'false'>('');
  const [pageNumber, setPageNumber] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const loadUsers = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await usersApi.getUsers({
        search: search.trim() || undefined,
        role: roleFilter,
        isActive: activeFilter === '' ? '' : activeFilter === 'true',
        pageNumber,
        pageSize: 10,
      });
      setData(res);
    } catch (err) {
      setError(extractApiError(err, 'Failed to load users.'));
    } finally {
      setLoading(false);
    }
  }, [search, roleFilter, activeFilter, pageNumber]);

  useEffect(() => {
    loadUsers();
  }, [loadUsers]);

  const handleRoleChange = async (userId: string, newRole: UserRole) => {
    setError(null);
    setSuccess(null);
    try {
      await usersApi.assignRole(userId, newRole);
      setSuccess(`Updated user role to ${newRole}.`);
      await loadUsers();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  const handleToggleStatus = async (target: UserProfile) => {
    setError(null);
    setSuccess(null);
    try {
      await usersApi.updateStatus(target.id, !target.isActive);
      setSuccess(`${target.fullName} is now ${!target.isActive ? 'active' : 'deactivated'}.`);
      await loadUsers();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  return (
    <DashboardLayout>
      <div className="space-y-6">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">User &amp; Role Management</h1>
          <p className="text-sm text-slate-500">
            Assign roles (`SuperAdmin`, `EventOrganiser`, `Participant`) and manage account access.
          </p>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-4 grid sm:grid-cols-3 gap-3">
          <div className="relative">
            <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-3" />
            <input
              type="text"
              value={search}
              onChange={(e) => {
                setSearch(e.target.value);
                setPageNumber(1);
              }}
              placeholder="Search name, email, department..."
              className="w-full rounded-xl border border-slate-300 pl-9 pr-3 py-2 text-sm"
            />
          </div>

          <select
            value={roleFilter}
            onChange={(e) => {
              setRoleFilter(e.target.value as UserRole | '');
              setPageNumber(1);
            }}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm bg-white"
          >
            <option value="">All Roles</option>
            <option value="SuperAdmin">SuperAdmin</option>
            <option value="EventOrganiser">EventOrganiser</option>
            <option value="Participant">Participant</option>
          </select>

          <select
            value={activeFilter}
            onChange={(e) => {
              setActiveFilter(e.target.value as '' | 'true' | 'false');
              setPageNumber(1);
            }}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm bg-white"
          >
            <option value="">All Statuses</option>
            <option value="true">Active Only</option>
            <option value="false">Deactivated Only</option>
          </select>
        </div>

        {error && <AlertBanner variant="error" message={error} onDismiss={() => setError(null)} />}
        {success && <AlertBanner variant="success" message={success} onDismiss={() => setSuccess(null)} />}

        {loading ? (
          <LoadingSpinner label="Loading users..." />
        ) : !data || data.items.length === 0 ? (
          <EmptyState title="No users found" description="Adjust your search or role filters." />
        ) : (
          <div className="bg-white rounded-2xl border border-slate-200 p-5 space-y-4">
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead className="text-xs uppercase text-slate-500 border-b border-slate-200">
                  <tr>
                    <th className="py-3 pr-4">User</th>
                    <th className="py-3 pr-4">Department</th>
                    <th className="py-3 pr-4">Current Role</th>
                    <th className="py-3 pr-4">Status</th>
                    <th className="py-3 text-right">Manage</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {data.items.map((u) => {
                    const isSelf = u.id === currentUser?.id;
                    const primaryRole = u.roles[0] ?? 'Participant';
                    return (
                      <tr key={u.id} className="hover:bg-slate-50">
                        <td className="py-3 pr-4">
                          <p className="font-semibold text-slate-900">{u.fullName}</p>
                          <p className="text-xs text-slate-500">{u.email}</p>
                        </td>
                        <td className="py-3 pr-4 text-slate-600">{u.department || '—'}</td>
                        <td className="py-3 pr-4">
                          <RoleBadge role={primaryRole} />
                        </td>
                        <td className="py-3 pr-4">
                          <span
                            className={`px-2.5 py-0.5 rounded-full text-xs font-medium ${
                              u.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-rose-50 text-rose-700'
                            }`}
                          >
                            {u.isActive ? 'Active' : 'Inactive'}
                          </span>
                        </td>
                        <td className="py-3 text-right space-x-2 whitespace-nowrap">
                          <select
                            disabled={isSelf}
                            value={primaryRole}
                            onChange={(e) => handleRoleChange(u.id, e.target.value as UserRole)}
                            className="rounded-lg border border-slate-300 px-2 py-1 text-xs bg-white disabled:opacity-50"
                          >
                            <option value="Participant">Participant</option>
                            <option value="EventOrganiser">EventOrganiser</option>
                            <option value="SuperAdmin">SuperAdmin</option>
                          </select>
                          <button
                            type="button"
                            disabled={isSelf}
                            onClick={() => handleToggleStatus(u)}
                            className="px-2.5 py-1 rounded-lg border border-slate-300 text-xs font-medium text-slate-700 hover:bg-slate-100 disabled:opacity-50 cursor-pointer"
                          >
                            {u.isActive ? 'Deactivate' : 'Activate'}
                          </button>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>

            <Pagination
              pageNumber={data.pageNumber}
              totalPages={data.totalPages}
              totalCount={data.totalCount}
              onPageChange={setPageNumber}
            />
          </div>
        )}
      </div>
    </DashboardLayout>
  );
}
