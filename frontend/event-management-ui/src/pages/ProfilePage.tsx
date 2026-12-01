import { useState, type FormEvent } from 'react';
import { authApi } from '../api/authApi';
import { extractApiError } from '../api/client';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { AlertBanner } from '../components/ui/Feedback';
import { RoleBadge } from '../components/ui/StatusBadge';
import { useAuth } from '../context/AuthContext';

export function ProfilePage() {
  const { user, refreshProfile } = useAuth();

  const [profileForm, setProfileForm] = useState({
    fullName: user?.fullName ?? '',
    department: user?.department ?? '',
    jobTitle: user?.jobTitle ?? '',
    phoneNumber: user?.phoneNumber ?? '',
  });
  const [profileSaving, setProfileSaving] = useState(false);
  const [profileMsg, setProfileMsg] = useState<string | null>(null);
  const [profileErr, setProfileErr] = useState<string | null>(null);

  const [pwdForm, setPwdForm] = useState({
    currentPassword: '',
    newPassword: '',
    confirmNewPassword: '',
  });
  const [pwdSaving, setPwdSaving] = useState(false);
  const [pwdMsg, setPwdMsg] = useState<string | null>(null);
  const [pwdErr, setPwdErr] = useState<string | null>(null);

  const handleSaveProfile = async (e: FormEvent) => {
    e.preventDefault();
    setProfileErr(null);
    setProfileMsg(null);
    setProfileSaving(true);
    try {
      await authApi.updateProfile({
        fullName: profileForm.fullName.trim(),
        department: profileForm.department.trim() || undefined,
        jobTitle: profileForm.jobTitle.trim() || undefined,
        phoneNumber: profileForm.phoneNumber.trim() || undefined,
      });
      await refreshProfile();
      setProfileMsg('Profile updated successfully.');
    } catch (err) {
      setProfileErr(extractApiError(err));
    } finally {
      setProfileSaving(false);
    }
  };

  const handleChangePassword = async (e: FormEvent) => {
    e.preventDefault();
    setPwdErr(null);
    setPwdMsg(null);
    if (pwdForm.newPassword !== pwdForm.confirmNewPassword) {
      setPwdErr('New passwords do not match.');
      return;
    }
    setPwdSaving(true);
    try {
      await authApi.changePassword(pwdForm);
      setPwdMsg('Password changed successfully.');
      setPwdForm({ currentPassword: '', newPassword: '', confirmNewPassword: '' });
    } catch (err) {
      setPwdErr(extractApiError(err));
    } finally {
      setPwdSaving(false);
    }
  };

  return (
    <DashboardLayout>
      <div className="max-w-4xl space-y-6">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h1 className="text-2xl font-bold text-slate-900">My Profile</h1>
            <p className="text-sm text-slate-500">{user?.email}</p>
          </div>
          <div className="flex gap-2">
            {user?.roles.map((r) => (
              <RoleBadge key={r} role={r} />
            ))}
          </div>
        </div>

        <div className="grid md:grid-cols-2 gap-6">
          <form
            onSubmit={handleSaveProfile}
            className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
          >
            <h2 className="text-base font-bold text-slate-900">Personal Details</h2>
            {profileErr && <AlertBanner variant="error" message={profileErr} />}
            {profileMsg && <AlertBanner variant="success" message={profileMsg} />}

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Full Name *</label>
              <input
                type="text"
                required
                value={profileForm.fullName}
                onChange={(e) => setProfileForm({ ...profileForm, fullName: e.target.value })}
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Department</label>
              <input
                type="text"
                value={profileForm.department}
                onChange={(e) => setProfileForm({ ...profileForm, department: e.target.value })}
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Job Title</label>
              <input
                type="text"
                value={profileForm.jobTitle}
                onChange={(e) => setProfileForm({ ...profileForm, jobTitle: e.target.value })}
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Phone Number</label>
              <input
                type="tel"
                value={profileForm.phoneNumber}
                onChange={(e) => setProfileForm({ ...profileForm, phoneNumber: e.target.value })}
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
              />
            </div>

            <button
              type="submit"
              disabled={profileSaving}
              className="px-5 py-2.5 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700 disabled:opacity-50 cursor-pointer"
            >
              {profileSaving ? 'Saving...' : 'Save Changes'}
            </button>
          </form>

          <form
            onSubmit={handleChangePassword}
            className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4 h-fit"
          >
            <h2 className="text-base font-bold text-slate-900">Change Password</h2>
            {pwdErr && <AlertBanner variant="error" message={pwdErr} />}
            {pwdMsg && <AlertBanner variant="success" message={pwdMsg} />}

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Current Password
              </label>
              <input
                type="password"
                required
                value={pwdForm.currentPassword}
                onChange={(e) => setPwdForm({ ...pwdForm, currentPassword: e.target.value })}
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">New Password</label>
              <input
                type="password"
                required
                minLength={8}
                value={pwdForm.newPassword}
                onChange={(e) => setPwdForm({ ...pwdForm, newPassword: e.target.value })}
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Confirm New Password
              </label>
              <input
                type="password"
                required
                value={pwdForm.confirmNewPassword}
                onChange={(e) => setPwdForm({ ...pwdForm, confirmNewPassword: e.target.value })}
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
              />
            </div>

            <button
              type="submit"
              disabled={pwdSaving}
              className="px-5 py-2.5 rounded-xl bg-slate-900 text-white text-sm font-semibold hover:bg-slate-800 disabled:opacity-50 cursor-pointer"
            >
              {pwdSaving ? 'Updating...' : 'Update Password'}
            </button>
          </form>
        </div>
      </div>
    </DashboardLayout>
  );
}
