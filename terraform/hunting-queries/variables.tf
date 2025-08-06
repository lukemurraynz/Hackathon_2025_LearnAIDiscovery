variable "sentinel_workspace_id" {
  description = "The resource ID of the Sentinel workspace"
  type        = string
}

variable "query_name_prefix" {
  description = "Prefix for hunting query names"
  type        = string
  default     = "HSO-"
}