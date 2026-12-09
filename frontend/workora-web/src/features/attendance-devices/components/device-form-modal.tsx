'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { useRefreshDevices } from '../hooks/useAttendanceDevices';
import { DeviceMessages as Msg } from '../messages';
import { attendanceDevicesService as svc } from '../services/attendance-devices.service';
import type { AttendanceDevice, IssuedDeviceKey } from '../types';

/** Adds a device (and hands its new key on) or edits one. `device` null with `open` adds. */
export function DeviceFormModal({ open, device, onOpenChange, onIssued }: {
  open: boolean; device: AttendanceDevice | null; onOpenChange: (v: boolean) => void; onIssued: (issued: IssuedDeviceKey) => void;
}) {
  const { data: branches } = useLookup('branches');
  const refresh = useRefreshDevices();
  const [name, setName] = useState('');
  const [serial, setSerial] = useState('');
  const [branchId, setBranchId] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!open) return;
    setName(device?.name ?? '');
    setSerial(device?.serialNumber ?? '');
    setBranchId(device?.branchId ? String(device.branchId) : '');
    setError(null);
  }, [open, device]);

  const save = async () => {
    if (!name.trim()) { setError(Msg.NameRequired); return; }
    setSaving(true);
    setError(null);
    const input = { name: name.trim(), serialNumber: serial.trim() || null, branchId: branchId ? Number(branchId) : null };
    try {
      if (device) {
        await svc.update(device.id, input);
        toast.success(Msg.Saved);
      } else {
        onIssued(await svc.register(input));
      }
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message || Msg.SaveFailed);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={device ? Msg.EditDevice : Msg.AddDevice}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button type="submit" form="device-form" loading={saving}>{Msg.Save}</Button></>}>
      <form id="device-form" noValidate className="grid gap-4" onSubmit={(e) => { e.preventDefault(); void save(); }}>
        {error && <p role="alert" className="text-sm text-red-600">{error}</p>}
        <Field label={Msg.Name} htmlFor="dv-name">
          <Input id="dv-name" maxLength={100} placeholder={Msg.NamePlaceholder} value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <Field label={Msg.Serial} htmlFor="dv-serial">
          <Input id="dv-serial" maxLength={100} value={serial} onChange={(e) => setSerial(e.target.value)} />
        </Field>
        <Field label={Msg.Branch} htmlFor="dv-branch">
          <Select id="dv-branch" value={branchId} onChange={(e) => setBranchId(e.target.value)}>
            <option value="">{Msg.NoBranch}</option>
            {branches?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </Select>
        </Field>
      </form>
    </Modal>
  );
}
