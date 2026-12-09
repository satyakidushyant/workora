'use client';

import { Copy } from 'lucide-react';
import { Button } from '@workora/shared/components/ui/button';
import { Modal } from '@workora/shared/components/ui/modal';
import { API_BASE_URL } from '@workora/shared/lib/axios';
import { toast } from '@workora/shared/store/toast.store';
import { DeviceMessages as Msg } from '../messages';
import type { IssuedDeviceKey } from '../types';

/** Shows a device's new key once, with where and how the device sends punches. */
export function DeviceKeyModal({ issued, onClose }: { issued: IssuedDeviceKey | null; onClose: () => void }) {
  const copy = async () => {
    if (!issued) return;
    try {
      await navigator.clipboard.writeText(issued.key);
      toast.success(Msg.Copied);
    } catch {
      toast.error(Msg.CopyFailed);
    }
  };

  return (
    <Modal open={!!issued} onOpenChange={(v) => !v && onClose()} title={issued ? Msg.KeyTitle(issued.device.name) : ''}
      footer={<Button onClick={onClose}>{Msg.Done}</Button>}>
      {issued && (
        <div className="space-y-3 text-sm text-slate-600 dark:text-slate-400">
          <p className="font-medium text-amber-800 dark:text-amber-300">{Msg.KeyOnce}</p>
          <div className="flex items-center gap-2">
            <code className="min-w-0 flex-1 break-all rounded-md bg-slate-100 px-3 py-2 font-mono text-xs text-slate-900 dark:bg-slate-800 dark:text-slate-100">{issued.key}</code>
            <Button variant="secondary" size="sm" onClick={() => void copy()}><Copy className="h-4 w-4" aria-hidden /> {Msg.Copy}</Button>
          </div>
          <p>{Msg.KeyHow}</p>
          <code className="block break-all rounded-md bg-slate-100 px-3 py-2 font-mono text-xs dark:bg-slate-800">POST {API_BASE_URL}/api/v1/device/punches</code>
          <p className="text-xs">{Msg.KeyBody}</p>
        </div>
      )}
    </Modal>
  );
}
