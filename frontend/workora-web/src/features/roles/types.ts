export interface Role {
  id: string;
  name: string;
  description: string | null;
  isSystemRole: boolean;
  userCount: number;
  permissionCount: number;
  createdAt: string;
}

export interface Permission {
  id: string;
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
