'use client';

import { Upload } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshAttendance } from '@/features/attendance/hooks/useAttendance';
import { useAttendanceDevices } from '../hooks/useAttendanceDevices';
import { DeviceMessages as Msg } from '../messages';
import { batches, MaxFilePunches, readPunchFile } from '../punch-file';
import { attendanceDevicesService as svc } from '../services/attendance-devices.service';
import type { DevicePunch, PunchBatchResult } from '../types';

const MaxShownErrors = 8;

/** Reads a device's export file in the browser and uploads its punches, 1,000 at a time. */
export function PunchUpload() {
  const { data: devices } = useAttendanceDevices();
  const refresh = useRefreshAttendance();
  const [deviceId, setDeviceId] = useState('');
  const [punches, setPunches] = useState<DevicePunch[]>([]);
  const [errors, setErrors] = useState<string[]>([]);
  const [uploading, setUploading] = useState(false);
  const [result, setResult] = useState<PunchBatchResult | null>(null);

  const choose = async (file: File | undefined) => {
    setResult(null);
    setPunches([]);
    setErrors([]);
    if (!file) return;
    const read = readPunchFile(await file.text());
    if (read.errors.length) setErrors(read.errors);
    else if (!read.punches.length) setErrors([Msg.EmptyFile]);
    else if (read.punches.length > MaxFilePunches) setErrors([Msg.TooManyLines(MaxFilePunches)]);
    else setPunches(read.punches);
  };

  const upload = async () => {
    setUploading(true);
    const total: PunchBatchResult = { received: 0, applied: 0, duplicates: 0, unknownEmployees: 0, notEmployed: 0, outOfRange: 0, daysUpdated: 0 };
    try {
      for (const batch of batches(punches)) {
        const r = await svc.upload(deviceId ? Number(deviceId) : null, batch);
        (Object.keys(total) as (keyof PunchBatchResult)[]).forEach((k) => { total[k] += r[k]; });
      }
      toast.success(Msg.UploadDone);
      setPunches([]);
    } catch (e) {
      toast.error(ApiError.from(e).message || Msg.UploadFailed);
    } finally {
      if (total.received) setResult(total);
      setUploading(false);
      await refresh();
    }
  };

  return (
    <Card>
      <CardHeader title={Msg.TabUpload} description={Msg.UploadIntro} />
      <div className="space-y-4 p-4">
        <p className="text-xs text-slate-500">{Msg.UploadFormats}</p>
        <div className="flex flex-wrap items-end gap-3">
          <Field label={Msg.File} htmlFor="pu-file">
            <Input id="pu-file" type="file" accept=".csv,.txt,text/csv,text/plain" className="w-72" onChange={(e) => void choose(e.target.files?.[0])} />
          </Field>
          <Field label={Msg.FromDevice} htmlFor="pu-device">
            <Select id="pu-device" className="w-56" value={deviceId} onChange={(e) => setDeviceId(e.target.value)}>
              <option value="">{Msg.NotFromDevice}</option>
              {devices?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
            </Select>
          </Field>
          <Button loading={uploading} disabled={!punches.length} onClick={() => void upload()}><Upload className="h-4 w-4" aria-hidden /> {Msg.Upload}</Button>
        </div>
        {punches.length > 0 && <p className="text-sm text-slate-700 dark:text-slate-300">{Msg.Ready(punches.length)}</p>}
        {errors.length > 0 && (
          <div role="alert" className="text-sm text-red-600">
            <p>{errors.length === 1 && !errors[0]!.startsWith('Line') ? errors[0] : Msg.LineErrors(errors.length)}</p>
            {errors[0]!.startsWith('Line') && (
              <ul className="mt-1 list-disc pl-5">{errors.slice(0, MaxShownErrors).map((e) => <li key={e}>{e}</li>)}</ul>
            )}
          </div>
        )}
        {result && (
          <div className="rounded-md bg-slate-50 p-3 text-sm text-slate-700 dark:bg-slate-800 dark:text-slate-300">
            <p>{Msg.Result(result)}</p>
            <p className="mt-1 text-xs text-slate-500">{Msg.ResultNote}</p>
          </div>
        )}
      </div>
    </Card>
  );
}
