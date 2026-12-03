export interface Role {
  id: number;
  name: string;
  description: string | null;
  isSystemRole: boolean;
  userCount: number;
  permissionCount: number;
  createdAt: string;
}

export interface Permission {
  id: number;
  code: string;
  name: string;
  module: string;
  description: string | null;
}

export interface RoleDetail extends Role {
  permissions: Permission[];
}

export interface ModulePermissions {
  module: string;
  permissions: Permission[];
}
