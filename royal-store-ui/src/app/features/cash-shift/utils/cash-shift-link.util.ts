/** Where a shift is closed or, once the system closed it, validated: the management page, by id. */
export const cashShiftManagementLink = (id: string): { commands: string[]; queryParams: Record<string, string> } => ({
  commands: ['/cash-shift/management'],
  queryParams: { shift: id },
});
